using main.contents;
using main.contents.Building;
using main.contents.Alt;
using main.contents.Construction;
using main.contents.Result;
using main.contentslist;
using main.subcontents.ConstructionWindow;
using Microsoft.Web.WebView2.Core;
using System.Timers;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using static main.contents.Model;
using static main.MainContents;
using main.contents.Result.Building_Report;

namespace main
{
    public delegate bool OnOpenProc(Form form);

    // 페이지 전환 시 데이터 확인을 위한 인터페이스
    public interface IConfirmable
    {
        bool ValidateAndSave(bool isManualSave = false);
    }

    public partial class MainContents : Form
    {
        public enum FormID
        {
            General =0,
            EnergyUse,
            ConstructionCW,
            ConstructionWall,
            ConstructionRoof,
            ConstructionFloor,
            ConstructionWindow,
            ConstructionDoor,
            Model,
            Shade,
            ConstructionBlind,
            ThermalBridge,
            ZoneGeneral,
            ZoneEnvelope,
            ZoneLighting,
            ZoneSystem,
            EquipmentList,
            AHUSystem,
            DHWSystem,
            HeatingSystem,
            CoolingSystem,
            PV,
            FuelCell,
            WindPower,
            SupplyRate,
            EIndependenceRatio,
            Element_Report,
            Algorithm_Report,
            FormDebug,
            List_ConstructionWindow,
            List_ConstructionCW,
            SubWindow,
            List_Floor,
            List_Zone,
            List_ConstructionWall,
            List_ConstructionRoof,
            List_ConstructionFloor,
            PrintReport_HCneed,
            List_CoolingSystem,
            List_HeatingSystem,
            Intro,
            ProjectList,
            OpenProject,
            List_RESystem,
            Algorithm_Lighting,
            Algorithm_Heating,
            Algorithm_Cooling,
            Algorithm_DHSystem,
            Algorithm_AHUSystem,
            List_DHWSystem,
            List_ConstructionBlind,
            List_ConstructionDoor,
            Report_Elec,
            List_PV,
            List_FuelCell,
            List_WindPower,
            PrintReport_Main,
            List_AHUSystem,
            List_Alt,
            AltMain,
            Element_Structure,
            Element_Win,
            Element_Lighting,
            Element_ElecHP,
            Element_GasHP,
            Element_Boiler,
            Element_Chielr,
            Element_RESystem,
            Report_Gas,
            List_SolarTherm,
            SolarTherm,
            None

        }
        Form[] forms = new Form[] { new General(), new EnergyUse(),
            new ConstructionCW(), new ConstructionWall(), new ConstructionRoof(), new ConstructionFloor(), new ConstructionWindow(), new ConstructionDoor(),
            new Model(), new Shade(), new ConstructionBlind(), new ThermalBridge(),
            new ZoneGeneral(), new ZoneEnvelope(), new ZoneLighting(), new ZoneSystem(),
            new EquipmentList(),new AHUSystem(), new DHWSystem(), new HeatingSystem(), new CoolingSystem(),
            new PV(), new FuelCell(), new WindPower(), new SupplyRatio(), new EIndependenceRate(),
            new Element_Report_Main(), new Algorithm_Report(),
            new FormDebug(),
            new List_ConstructionWindow(),new List_ConstructionCW(),new SubWindow(),
            new List_Floor(), new List_Zone(),
            new List_ConstructionWall(), new List_ConstructionRoof(), new List_ConstructionFloor(), new Algorithm_EnergyNeed(),new List_CoolingSystem(), new List_HeatingSystem(),
            new Intro(), new ProjectList(), new OpenProject(), new List_RESystem(),
            new Algorithm_Lighting(),new Algorithm_Heating(),new Algorithm_Cooling(),new Algorithm_DHW(),new Algorithm_AHU(),
            new List_DHWSystem(),new List_ConstructionBlind(),new List_ConstructionDoor(),
            new Report_Elec(), 
            new List_PV(),new List_FuelCell(),new List_WindPower(),
            new Building_Report(),
            new List_AHUSystem(),
            new List_Alt(), new AltMain(),
            new Element_Structure(),new Element_Win(),new Element_Lighting(),new Element_ElecHP(),new Element_GasHP(),new Element_Boiler(),new Element_Chiler(),new Element_RESystem(),
            new Report_Gas(), new List_SolarTherm(),new SolarTherm()
        }; 
        bool scriptable = false;
        public class FormParam
        {
            public int formID { get; set; }
            public string? ID { get; set; }
        }
        static FormParam? formParam;
        static public String? selID;
        static public String[]? selectInfo;
        static public FormID currentForm = FormID.General;
        static public string selID_old = "";
        static public FormID previousForm = FormID.None;
        static public string previousFormID = "";
        static public MainContents Instance = null;
        int tick_old = 0;
        bool ticked = false;

        public MainContents()
        {
            InitializeComponent();
            Instance = this;

            webView21.Source = new Uri(Program.gPath + "menu.html");
            webView21.Location.Offset(0, 0);
            webView21.Size = this.ClientSize;

            InitializeAsync();

            Program.DB.initTables(DB.type.ProjDB);

            foreach (FormMain openForm in Application.OpenForms)
            {
                if (openForm.Name == "FormMain")
                {
                    int i = -1;
                    while (++i < forms.Length)
                    {
                        forms[i].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[i]);
                        Program.UTIL.IgnoreGridError(forms[i]);
                    }

                    return;
                }
            }
        }

        async void InitializeAsync()
        {
            await webView21.EnsureCoreWebView2Async(null);
            webView21.CoreWebView2.WebMessageReceived += OnJSMessage;
            webView21.CoreWebView2.NavigationCompleted += OnNaviCompleted;
        }
        public void refreshWebCtrl()
        {
            webView21.Source = new Uri(Program.gPath + "menu.html?n=2",true);

            Model f = (Model)forms[8];

            f.DoLoadForm(0);
        }
        public static bool OnLoadProc(Form form)
        {
            // 같은 폼 내에서 다른 항목으로 이동하는 경우에만 확인
            if (previousFormID != null && previousFormID != "" && 
                formParam.ID != null && formParam.ID != "")
            {
                // 현재 formParam을 이용해서 비교용 문자열 생성
                string currentFormIDString = $"{{\"formID\":{formParam.formID},\"ID\":\"{formParam.ID}\"}}";
                
                // 이전 항목과 현재 항목이 다른 경우에만 확인
                if (previousFormID != currentFormIDString)
                {
                    // previousFormID에서 formID 추출하여 같은 폼인지 확인
                    string previousFormIDValue = "";
                    try
                    {
                        int formIDStart = previousFormID.IndexOf("\"formID\":") + 9;
                        int formIDEnd = previousFormID.IndexOf(",", formIDStart);
                        if (formIDStart > 8 && formIDEnd > formIDStart)
                        {
                            previousFormIDValue = previousFormID.Substring(formIDStart, formIDEnd - formIDStart).Trim();
                        }
                    }
                    catch
                    {
                        previousFormIDValue = "";
                    }
                    
                    // 같은 폼 내에서만 확인 (다른 폼으로 이동하는 경우는 DoLoadForm에서 처리)
                    if (previousFormIDValue == formParam.formID.ToString())
                    {
                        // 이전 폼에 대해 데이터 확인
                        if (Instance != null)
                        {
                    // 이전 폼이 IConfirmable을 구현하는지 확인
                    if (int.TryParse(previousFormIDValue, out int prevFormID) && 
                        prevFormID < Instance.forms.Length)
                    {
                        Form previousFormInstance = Instance.forms[prevFormID];
                        
                        if (previousFormInstance is IConfirmable confirmableForm)
                        {
                            // 이전 폼의 데이터가 있는지 확인하고, 있으면 사용자에게 확인 요청
                            if (!confirmableForm.ValidateAndSave())
                            {
                                return false; // 항목 전환 취소
                            }
                        }
                    }
                        }
                    }
                }
            }

            if (formParam.formID == 0)
            {
                General f = (General)form;

                f.LoadData(formParam.ID);
            }
            if (formParam.formID == 1)
            {
                EnergyUse f = (EnergyUse)form;

                f.LoadData(formParam.ID);
            }
            if (formParam.formID == 2)
            {
                ConstructionCW f = (ConstructionCW)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 3)
            {
                ConstructionWall f = (ConstructionWall)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 4)
            {
                ConstructionRoof f = (ConstructionRoof)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 5)
            {
                ConstructionFloor f = (ConstructionFloor)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 6)
            {
                ConstructionWindow f = (ConstructionWindow)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 7)
            {
                ConstructionDoor f = (ConstructionDoor)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 8)
            {
                Model f = (Model)form;

                f.DoLoadForm(Int32.Parse(formParam.ID));
            }
            else if (formParam.formID == 10)
            {
                ConstructionBlind f = (ConstructionBlind)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 12)
            {
                ZoneGeneral f = (ZoneGeneral)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 13)
            {
                ZoneEnvelope f = (ZoneEnvelope)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 14)
            {
                ZoneLighting f = (ZoneLighting)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 17)
            {
                AHUSystem f = (AHUSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 18)
            {
                DHWSystem f = (DHWSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 19)
            {
                HeatingSystem f = (HeatingSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 20)
            {
                CoolingSystem f = (CoolingSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 21)
            {
                PV f = (PV)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 22)
            {
                FuelCell f = (FuelCell)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 23)
            {
                WindPower f = (WindPower)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 26)
            {
                Element_Report_Main f = (Element_Report_Main)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 27)
            {
                Algorithm_Report f = (Algorithm_Report)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 29)
            {
                List_ConstructionWindow f = (List_ConstructionWindow)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 30)
            {
                List_ConstructionCW f = (List_ConstructionCW)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 31)
            {
                SubWindow f = (SubWindow)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 32)
            {
                List_Floor f = (List_Floor)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 33)
            {
                List_Zone f = (List_Zone)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 34)
            {
                List_ConstructionWall f = (List_ConstructionWall)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 35)
            {
                List_ConstructionRoof f = (List_ConstructionRoof)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 36)
            {
                List_ConstructionFloor f = (List_ConstructionFloor)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 37)
            {
                Algorithm_EnergyNeed f = (Algorithm_EnergyNeed)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 38)
            {
                List_CoolingSystem f = (List_CoolingSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 39)
            {
                List_HeatingSystem f = (List_HeatingSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 40)
            {
                Intro f = (Intro)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 41)
            {
                ProjectList f = (ProjectList)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 42)
            {
                OpenProject f = (OpenProject)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 43)
            {
                List_RESystem f = (List_RESystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 44)
            {
                Algorithm_Lighting f = (Algorithm_Lighting)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 45)
            {
                Algorithm_Heating f = (Algorithm_Heating)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 46)
            {
                Algorithm_Cooling f = (Algorithm_Cooling)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 47)
            {
                Algorithm_DHW f = (Algorithm_DHW)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 48)
            {
                Algorithm_AHU f = (Algorithm_AHU)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 49)
            {
                List_DHWSystem f = (List_DHWSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 50)
            {
                List_ConstructionBlind f = (List_ConstructionBlind)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 51)
            {
                List_ConstructionDoor f = (List_ConstructionDoor)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 52)
            {
                Report_Elec f = (Report_Elec)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 53)
            {
                List_PV f = (List_PV)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 54)
            {
                List_FuelCell f = (List_FuelCell)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 55)
            {
                List_WindPower f = (List_WindPower)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 56)
            {
                Building_Report f = (Building_Report)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 57)
            {
                List_AHUSystem f = (List_AHUSystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 58)
            {
                List_Alt f = (List_Alt)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 59)
            {
                AltMain f = (AltMain)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 60)
            {
                Element_Structure f = (Element_Structure)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 61)
            {
                Element_Win f = (Element_Win)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 62)
            {
                Element_Lighting f = (Element_Lighting)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 63)
            {
                Element_ElecHP f = (Element_ElecHP)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 64)
            {
                Element_GasHP f = (Element_GasHP)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 65)
            {
                Element_Boiler f = (Element_Boiler)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 66)
            {
                Element_Chiler f = (Element_Chiler)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 67)
            {
                Element_RESystem f = (Element_RESystem)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 68)
            {
                Report_Gas f = (Report_Gas)form;

                f.LoadData(formParam.ID);
            }
            else if(formParam.formID == 69)
            {
                List_SolarTherm f = (List_SolarTherm)form;

                f.LoadData(formParam.ID);
            }
            else if (formParam.formID == 70)
            {
                SolarTherm f = (SolarTherm)form;

                f.LoadData(formParam.ID);
            }
            return true;
        }

        private bool Deserialize(String data)
        {
            try
            {
                formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>(data);

                return true;

            }
            catch (Exception ex)
            {
                return false;
            }
        }
        private void timer1_3DModel_Tick(object sender, EventArgs e)
        {
            timer1.Enabled = false;
            timer1.Tick -= timer1_3DModel_Tick;
            if (selID != "{\"formID\":99999991}" || currentForm != FormID.Model || ticked) { return; }
            ticked = true;

            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "obj 파일 (*.obj)|*.obj";
                openFileDialog.FilterIndex = 1;
                openFileDialog.RestoreDirectory = true;
                if (openFileDialog.ShowDialog() != DialogResult.OK) { return; }
                bool hasModelData = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호").Length > 0 || Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "아이디").Length > 0;
                if (hasModelData && MessageBox.Show("모델을 교체하면 기존 존·외피·조명·차양·열교 정보가 삭제됩니다. 계속하시겠습니까?", "모델 교체", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
                Program.UTIL.load3DModel(openFileDialog.FileName);
            }
        }

        void OnJSMessage(object sender, CoreWebView2WebMessageReceivedEventArgs args)
        {
            int tick = Environment.TickCount;
            selID = args.TryGetWebMessageAsString();

            // 새 메뉴 메시지가 오면 이전 모델 열기 예약을 취소한다.
            timer1.Enabled = false;
            timer1.Tick -= timer1_3DModel_Tick;
            timer1.Interval = 1; // 1ms 지연
            timer1.Tick -= Timer1_JSMessage_Tick; // 기존 이벤트 핸들러 제거
            timer1.Tick += Timer1_JSMessage_Tick; // 새 이벤트 핸들러 추가
            timer1.Enabled = true;
        }

        private void Timer1_JSMessage_Tick(object sender, EventArgs e)
        {
            timer1.Enabled = false; // 타이머 중지
            timer1.Tick -= Timer1_JSMessage_Tick; // 이벤트 핸들러 제거
            
            try
            {
                ProcessJSMessage(selID, Environment.TickCount);
            }
            catch (Exception ex)
            {
                selID_old = "";
                System.Diagnostics.Debug.WriteLine(ex);
                MessageBox.Show("화면 전환 중 오류가 발생했습니다.\r\n" + ex.ToString(), "화면 전환 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ProcessJSMessage(string message, int tick)
        {
            if (message == "{\"formID\":99999991}") // 3D 파일 열기
            {
                formParam = new FormParam { formID = 8, ID = "0" };
                DoLoadForm(8, OnLoadProc);

                ticked = false;
                timer1.Interval = 200;
                timer1.Tick -= timer1_3DModel_Tick; // 기존 이벤트 핸들러 제거
                timer1.Tick += new EventHandler(timer1_3DModel_Tick);
                timer1.Enabled = true;
            }
            else if (message != selID_old)
            {
                if (message.Contains("43"))
                {

                    if (formParam != null && (formParam.formID == 53 || formParam.formID == 54 || formParam.formID == 55 || formParam.formID == 69 || formParam.formID == 24 || formParam.formID == 25))
                    {
                        Program.UTIL.setObjInfo(ProjectList.CurProjID);

                        DoLoadForm(formParam.formID, OnLoadProc);
                        return;
                    }
                }
                if (Deserialize(message))
                {
                    if (formParam.formID == 8)
                    {
                        Program.UTIL.setObjInfo(ProjectList.CurProjID);
                        DoLoadForm(8, OnLoadProc);
                    }
                    else if (formParam.formID >= 0 && formParam.formID < 100)
                    {
                        DoLoadForm(formParam.formID, OnLoadProc);
                    }

                    if (message == "{\"formID\":37,\"ID\":\"Result_0\"}")
                    {
                        message = "37";
                    }
                }
                else
                {
                    String json = "{\"formID\":" + message + ",\"ID\":\"0\"}";

                    if (Deserialize(json))
                    {
                        if (formParam.formID == 8)
                        {
                            Program.UTIL.setObjInfo(ProjectList.CurProjID);

                            DoLoadForm(8, OnLoadProc);
                        }
                        else if (formParam.formID >= 0 && formParam.formID < 100)
                        {
                            DoLoadForm(formParam.formID, OnLoadProc);
                        }
                    }
                    else
                    {
                        selectInfo = message.Split("::");
                        if (selectInfo.Length < 3 || selectInfo[0] == "---") {
                            return;
                        }

                        if (selectInfo[0] == "selectspc")
                        {
                            Program.UTIL.select3DObject("---::" + selectInfo[1] + "::---");
                        }
                        else if (selectInfo[0] == "selectbdg")
                        {
                            Program.UTIL.select3DObject(message);
                        }
                        // [열교 3단계 하이라이트] 개별 열교 선분 선택
                        else if (selectInfo[0] == "selectedg")
                        {
                            Program.UTIL.select3DObject(message);
                        }
                        else
                        {
                            Program.UTIL.select3DObject("---::---::" + selectInfo[2]);
                        }

                        if (message.IndexOf("::CW") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"3\"}");
                        }
                        else if (message.IndexOf("::WL::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"4\"}");
                        }
                        else if (message.IndexOf("::RF::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"5\"}");
                        }
                        else if (message.IndexOf("::FL::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"6\"}");
                        }
                        else if (message.IndexOf("::WIN::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"7\"}");
                        }
                        else if (message.IndexOf("::DR::") >= 0)   
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"8\"}");
                        }
                        else if (message.IndexOf("::IW::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"9\"}");
                        }
                        else if (message.IndexOf("::SL::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"10\"}");
                        }
                        else if (message.IndexOf("selectspc::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"2\"}");
                        }
                        else if (message.IndexOf("selectbdg::") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"11\"}");
                        }                        
                        else if (message.IndexOf("RTB") >= 0 || message.IndexOf("WTB") >= 0)
                        {
                            formParam = System.Text.Json.JsonSerializer.Deserialize<FormParam>("{\"formID\":8,\"ID\":\"12\"}");
                        }
                        else
                        {
                            return;
                        }

                        DoLoadForm(formParam.formID, OnLoadProc);
                    }
                }
            }
            
            // 변수 업데이트
            tick_old = tick;
            selID_old = message;
        }
        void OnNaviCompleted(object sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            scriptable = true;
            int i = -1;
            while (++i < forms.Length)
            {
                try
                {
                if (i == 29)
                {
                    List_ConstructionWindow f = (List_ConstructionWindow)forms[i];

                    f.LoadData("");
                }
                else if (i == 22)
                {
                    FuelCell f = (FuelCell)forms[i];

                    f.LoadData("");
                }
                else if (i == 26)
                {
                    Element_Report_Main f = (Element_Report_Main)forms[i];

                    f.LoadData("");
                }
                else if (i == 27)
                {
                    Algorithm_Report f = (Algorithm_Report)forms[i];

                    f.LoadData("");
                }
                else if (i == 30)
                {
                    List_ConstructionCW f = (List_ConstructionCW)forms[i];

                    f.LoadData("");
                }
                else if (i == 32)
                {
                    List_Floor f = (List_Floor)forms[i];

                    f.LoadData("");
                }
                else if (i == 34)
                {
                    List_ConstructionWall f = (List_ConstructionWall)forms[i];

                    f.LoadData("");
                }
                else if (i == 35)
                {
                    List_ConstructionRoof f = (List_ConstructionRoof)forms[i];

                    f.LoadData("");
                }
                else if (i == 36)
                {
                    List_ConstructionFloor f = (List_ConstructionFloor)forms[i];

                    f.LoadData("");
                }
                else if (i == 38)
                {
                    List_CoolingSystem f = (List_CoolingSystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 39)
                {
                    List_HeatingSystem f = (List_HeatingSystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 43)
                {
                    List_RESystem f = (List_RESystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 44)
                {
                    Algorithm_Lighting f = (Algorithm_Lighting)forms[i];

                    f.LoadData("");
                }
                else if (i == 46)
                {
                    Algorithm_Cooling f = (Algorithm_Cooling)forms[i];

                    f.LoadData("");
                }
                else if (i == 49)
                {
                    List_DHWSystem f = (List_DHWSystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 50)
                {
                    List_ConstructionBlind f = (List_ConstructionBlind)forms[i];

                    f.LoadData("");
                }
                else if (i == 51)
                {
                    List_ConstructionDoor f = (List_ConstructionDoor)forms[i];

                    f.LoadData("");
                }
                else if (i == 53)
                {
                    List_PV f = (List_PV)forms[i];

                    f.LoadData("");
                }
                else if (i == 54)
                {
                    List_FuelCell f = (List_FuelCell)forms[i];

                    f.LoadData("");
                }
                else if (i == 55)
                {
                    List_WindPower f = (List_WindPower)forms[i];

                    f.LoadData("");
                }
                else if (i == 57)
                {
                    List_AHUSystem f = (List_AHUSystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 60)
                {
                    Element_Structure f = (Element_Structure)forms[i];

                    f.LoadData("");
                }
                else if (i == 61)
                {
                    Element_Win f = (Element_Win)forms[i];

                    f.LoadData("");
                }
                else if (i == 62)
                {
                    Element_Lighting f = (Element_Lighting)forms[i];

                    f.LoadData("");
                }
                else if (i == 63)
                {
                    Element_ElecHP f = (Element_ElecHP)forms[i];

                    f.LoadData("");
                }
                else if (i == 64)
                {
                    Element_GasHP f = (Element_GasHP)forms[i];

                    f.LoadData("");
                }
                else if (i == 65)
                {
                    Element_Boiler f = (Element_Boiler)forms[i];

                    f.LoadData("");
                }
                else if (i == 66)
                {
                    Element_Chiler f = (Element_Chiler)forms[i];

                    f.LoadData("");
                }
                else if (i == 67)
                {
                    Element_RESystem f = (Element_RESystem)forms[i];

                    f.LoadData("");
                }
                else if (i == 69)
                {
                    List_SolarTherm f = (List_SolarTherm)forms[i];

                    f.LoadData("");
                }
                else if (i == 70)
                {
                    SolarTherm f = (SolarTherm)forms[i];

                    f.LoadData("");
                }
                }
                catch (Exception)
                {
                    // 화면 하나에서 예외가 나도 나머지 화면들의 트리 메뉴 갱신은 계속 진행되도록 함
                }
            }
        }
        // 화면 이동이나 트리 갱신 없이 기존 레포트의 인쇄 데이터만 생성한다.
        internal string GetReportScript(FormID id, bool before, string[][] numbers)
        {
            Form form = forms[(int)id];
            switch (id)
            {
                case FormID.PrintReport_Main:
                    return before ? ((Building_Report)form).Report_Before() : ((Building_Report)form).Report_After();
                case FormID.Report_Elec:
                    return before ? new Error_Report_Elec().Error_Report() : new Saving_Report_Elec().Saving_Report();
                case FormID.Report_Gas:
                    return before ? new Error_Report_Gas().Error_Report() : new Saving_Report_Gas().Saving_Report();
                case FormID.PrintReport_HCneed:
                    return ((Algorithm_EnergyNeed)form).GetReportScript(numbers);
                case FormID.Algorithm_Heating:
                    return ((Algorithm_Heating)form).GetReportScript(numbers);
                case FormID.Algorithm_Cooling:
                    return ((Algorithm_Cooling)form).GetReportScript(numbers);
                case FormID.Algorithm_DHSystem:
                    return ((Algorithm_DHW)form).GetReportScript(numbers);
                case FormID.Algorithm_Lighting:
                    return ((Algorithm_Lighting)form).GetReportScript(numbers);
                case FormID.Algorithm_AHUSystem:
                    return ((Algorithm_AHU)form).GetReportScript(numbers);
                case FormID.Element_Structure:
                    return before ? ((Element_Structure)form).Report_Before() : ((Element_Structure)form).Report_After();
                case FormID.Element_Win:
                    return before ? ((Element_Win)form).Report_Before() : ((Element_Win)form).Report_After();
                case FormID.Element_Lighting:
                    return before ? ((Element_Lighting)form).Report_Before() : ((Element_Lighting)form).Report_After();
                case FormID.Element_ElecHP:
                    return before ? ((Element_ElecHP)form).Report_Before() : ((Element_ElecHP)form).Report_After();
                case FormID.Element_GasHP:
                    return before ? ((Element_GasHP)form).Report_Before() : ((Element_GasHP)form).Report_After();
                case FormID.Element_Boiler:
                    return before ? ((Element_Boiler)form).Report_Before() : ((Element_Boiler)form).Report_After();
                case FormID.Element_Chielr:
                    return before ? ((Element_Chiler)form).Report_Before() : ((Element_Chiler)form).Report_After();
                case FormID.Element_RESystem:
                    return ((Element_RESystem)form).Report_After();
                default:
                    throw new InvalidOperationException("인쇄 대상 레포트를 확인해 주세요.");
            }
        }

        public void DoLoadFormDirect(int idx)
        {
            string[][] value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral","프로젝트번호,프로젝트유형,프로젝트명");
            if(value.Length>0)
            {
                FormMain mainForm = Application.OpenForms["FormMain"] as FormMain;

                if (mainForm != null)
                {
                    mainForm.Text = "ZEROFIX        "+value[0][0] + "_" + value[0][2] + "_" + value[0][1];
                }
            }
            formParam.formID = idx;
            DoLoadForm(idx, OnLoadProc);
        }

        public void DoLoadForm(int idx, OnOpenProc proc = null)
        {
            // 현재 폼이 있고, 새로운 폼으로 전환하는 경우에만 확인
            if (previousForm != FormID.None && currentForm != FormID.None && currentForm != (FormID)idx)
            {
                Form currentFormInstance = forms[(int)currentForm];

                // IConfirmable 인터페이스를 구현한 폼인지 확인
                if (currentFormInstance is IConfirmable confirmableForm)
                {
                    // 데이터가 있는지 확인하고, 있으면 사용자에게 확인 요청
                    if (!confirmableForm.ValidateAndSave())
                    {
                        return; // 페이지 전환 취소
                    }
                }
            }

            // 화면 전환 시점 = "지금 저장해도 되는 순간". 밀려있던 변경을 디스크에 저장한다.
            Program.DB.saveProject();

            currentForm = FormID.None;
            int i = -1;
            while (++i < forms.Length)
            {
                forms[i].Hide();
            }

            currentForm = (FormID)idx;

            if (proc != null) proc(forms[idx]);

            forms[idx].Show();
            
            // 직접 화면 전환(+/복사 등) 후에도 같은 트리 메뉴로 돌아갈 수 있도록 이전 클릭 기록을 지운다.
            selID_old = "";
            // Show 작업 이후에 이전 페이지 정보 저장 (새 페이지가 로딩된 후)
            previousForm = currentForm;
            
            // selID에서 실제 ID 값 추출
            string actualID = "";
            if (selID != null && selID.Contains("\"ID\":"))
            {
                try
                {
                    // JSON에서 ID 값 추출
                    int idStart = selID.IndexOf("\"ID\":\"") + 6;
                    int idEnd = selID.IndexOf("\"", idStart);
                    if (idStart > 5 && idEnd > idStart)
                    {
                        actualID = selID.Substring(idStart, idEnd - idStart);
                    }
                }
                catch
                {
                    actualID = selID ?? "";
                }
            }
            else
            {
                actualID = selID ?? "";
            }
            
            // 현재 폼의 formID를 사용하여 저장 (formParam이 null일 수 있음)
            int currentFormID = (int)currentForm;
            previousFormID = $"{{\"formID\":{currentFormID},\"ID\":\"{actualID}\"}}";
        }

        // 상단 툴바 저장 버튼 / 프로그램 종료 시 호출한다.
        // 이들 진입점엔 setValue가 없으므로, 먼저 현재 화면(IConfirmable)의 입력값을 DB(메모리)에 반영시킨 뒤 디스크에 저장한다.
        public void SaveCurrentForm()
        {
            if (currentForm != FormID.None && (int)currentForm >= 0 && (int)currentForm < forms.Length)
            {
                if (forms[(int)currentForm] is IConfirmable confirmableForm)
                {
                    confirmableForm.ValidateAndSave(true);
                }
            }
            Program.DB.saveProject();
        }

        public void DoResizeMain(Size sz)
        {
            int i = -1;
            while (++i < forms.Length)
            {
                forms[i].Size = sz;
            }
        }

        private void OnResize(object sender, EventArgs e)
        {
            try
            {
                webView21.Location.Offset(0, 0);
                webView21.Size = this.ClientSize;
                webView21.Height = webView21.Size.Height - 4;
            }
            catch (Exception ex)
            {

            }
            
        }

        public void runScript(string script)
        {
            if (scriptable)
            {
                webView21.CoreWebView2.ExecuteScriptAsync(script);
            }
        }
        public void resetAll()
        {
            foreach (FormMain openForm in Application.OpenForms)
            {
                if (openForm.Name == "FormMain")
                {
                    int i = -1;
                    while (++i < forms.Length)
                    {
                        if (i != 41 && i != 8)
                        {
                            openForm.splitContainer1.Panel2.Controls.Remove(forms[i]);
                        }
                    }

                    forms[0] = new General();
                    forms[1] = new EnergyUse();
                    forms[2] = new ConstructionCW();
                    forms[3] = new ConstructionWall();
                    forms[4] = new ConstructionRoof();
                    forms[5] = new ConstructionFloor();
                    forms[6] = new ConstructionWindow();
                    forms[7] = new ConstructionDoor();
//                    forms[8] = new Model();
                    forms[9] = new Shade();
                    forms[10] = new ConstructionBlind();
                    forms[11] = new ThermalBridge();
                    forms[12] = new ZoneGeneral();
                    forms[13] = new ZoneEnvelope();
                    forms[14] = new ZoneLighting();
                    forms[15] = new ZoneSystem();
                    forms[16] = new EquipmentList();
                    forms[17] = new AHUSystem();
                    forms[18] = new DHWSystem();
                    forms[19] = new HeatingSystem();
                    forms[20] = new CoolingSystem();
                    forms[21] = new PV();
                    forms[22] = new FuelCell();
                    forms[23] = new WindPower();
                    forms[24] = new SupplyRatio();
                    forms[25] = new EIndependenceRate();
                    forms[26] = new Element_Report_Main();
                    forms[27] = new Algorithm_Report();
                    forms[28] = new FormDebug();
                    forms[29] = new List_ConstructionWindow();
                    forms[30] = new List_ConstructionCW();
                    forms[31] = new SubWindow();
                    forms[32] = new List_Floor();
                    forms[33] = new List_Zone();
                    forms[34] = new List_ConstructionWall();
                    forms[35] = new List_ConstructionRoof();
                    forms[36] = new List_ConstructionFloor();
                    forms[37] = new Algorithm_EnergyNeed();
                    forms[38] = new List_CoolingSystem();
                    forms[39] = new List_HeatingSystem();
                    forms[40] = new Intro();
                    //forms[41] = new ProjectList();
                    forms[42] = new OpenProject();
                    forms[43] = new List_RESystem();
                    forms[44] = new Algorithm_Lighting();
                    forms[45] = new Algorithm_Heating();
                    forms[46] = new Algorithm_Cooling();
                    forms[47] = new Algorithm_DHW();
                    forms[48] = new Algorithm_AHU();
                    forms[49] = new List_DHWSystem();
                    forms[50] = new List_ConstructionBlind();
                    forms[51] = new List_ConstructionDoor();
                    forms[52] = new Report_Elec();
                    forms[53] = new List_PV();
                    forms[54] = new List_FuelCell();
                    forms[55] = new List_WindPower();
                    forms[56] = new Building_Report();
                    forms[57] = new List_AHUSystem();
                    forms[58] = new List_Alt();
                    forms[59] = new AltMain();
                    forms[60] = new Element_Structure();
                    forms[61] = new Element_Win();
                    forms[62] = new Element_Lighting();
                    forms[63] = new Element_ElecHP();
                    forms[64] = new Element_GasHP();
                    forms[65] = new Element_Boiler();
                    forms[66] = new Element_Chiler();
                    forms[67] = new Element_RESystem();
                    forms[68] = new Report_Gas();
                    forms[69] = new List_SolarTherm ();
                    forms[70] = new SolarTherm();

                    i = -1;
                    while (++i < forms.Length)
                    {
                        if (i != 41 && i != 8)
                        {
                            forms[i].TopLevel = false;
                            openForm.splitContainer1.Panel2.Controls.Add(forms[i]);
                        }
                    }

                    webView21.Reload();

                    return;
                }
            }
        }
        public void ResetForm(int idx)
        {
            if (idx == 6)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionWindow();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 2)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionCW();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 3)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionWall();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 4)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionRoof();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 5)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionFloor();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 7)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionDoor();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 8)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new Model();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 10)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new ConstructionBlind();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 17)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new AHUSystem();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 18)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new DHWSystem();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 19)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new HeatingSystem();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 20)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new CoolingSystem();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 21)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new PV();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 22)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new FuelCell();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 23)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new WindPower();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
            else if (idx == 59)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new AltMain();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }

            else if (idx == 70)
            {
                foreach (FormMain openForm in Application.OpenForms)
                {
                    if (openForm.Name == "FormMain")
                    {
                        openForm.splitContainer1.Panel2.Controls.Remove(forms[idx]);
                        forms[idx] = new SolarTherm();
                        forms[idx].TopLevel = false;
                        openForm.splitContainer1.Panel2.Controls.Add(forms[idx]);
                        return;
                    }
                }
            }
        }
    }
}
