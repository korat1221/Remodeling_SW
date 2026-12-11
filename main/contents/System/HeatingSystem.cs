using main.contentslist;
using main.info;
using main.subcontents;
using main.subcontents.ConstructionCW;
using main.subcontents.CoolingSystem;
using main.subcontents.EquipmentList;
using main.subcontents.HeatingSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.Entity.Core.Metadata.Edm;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static main.DB;
using static System.ComponentModel.Design.ObjectSelectorEditor;

using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace main.contents
{
    public partial class HeatingSystem : Form, IConfirmable
    {
        String Num, Name; String SelectZone_nonsplit; String SelectAHU_nonsplit;
        String SystemLoacation, SLRL, Complex, MainSystem, Sub1System, Sub2System;
        String SelectBoiler_nonsplit, BoilerNum_nonsplit;
        String SelectSolar_nonsplit, SolarNum_nonsplit, SolarDirection_nonsplit, SolarDegree_nonsplit, SelectFC_nonsplit, FCNum_nonsplit, FCElecInstall_nonsplit, FCElecHeat_nonsplit;
        String SelectAS_nonsplit, ASNum_nonsplit; String SelectDH_nonsplit;
        String[] SelectHP_nonsplit = new String[3], HPNum_nonsplit = new String[3], HPSupply_nonsplit = new String[3], HPControl_nonsplit = new String[3]; //외기/지열/지하수 순 
        String PumpUse, PumpMethod, Pump1, Pump2, Pump1Valve, Pump2Valve, Pump1Control, Pump2Control; double Pump1Num, Pump2Num, Pump1Head, Pump2Head, Pump1Volume, Pump2Volume;
        String GPumpUse, GPumpMethod, GPump1, GPump2, GPump1Valve, GPump2Valve, GPump1Control, GPump2Control; double GPump1Num, GPump2Num, GPump1Head, GPump2Head, GPump1Volume, GPump2Volume;
        double MaxPipeLength;
        String ce1Type, ce2Type; int ce_SelectRow; int Boiler_SelectRow; int HP_SelectRow; int AS_SelectRow; int DH_SelectRow; int Solar_SelectRow; int FC_SelectRow;
        String StorageUse, StoragePumpUse, StoragePump, StorageInstall; double Vs;
        String StorageUseInstall;
        String[] SystemType = { "보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템", "연료전지" };
        //공급설비제어 추가
        String roomauto1, roomauto2; //생산설비제어 유형 선택
        String hydr1, hydr2; //공급설비에서 유량밸런스 종류

        double theta_flw, theta_ret;

        //분배열손실항목 추가
        double PipeIns_Ramda, SPipeIns_Ramda;
        String PipeIns, PipeD_SelectMode, HeatS_type, SPipeD_SelectMode; //직팽식인지 확인필요
        String SPipeIns;


        double ZoneArea, AhuArea; ArrayList SelectAHU_split = new ArrayList();
        ArrayList SelectZone_split = new ArrayList(); ArrayList SelectBoiler_split = new ArrayList(); ArrayList SelectAirHP_split = new ArrayList(); ArrayList SelectGroundHP_split = new ArrayList(); ArrayList SelectGWHP_split = new ArrayList(); ArrayList SelectSolar_split = new ArrayList(); ArrayList SelectAS_split = new ArrayList(); ArrayList SelectDH_split = new ArrayList(); ArrayList SelectFC_split = new ArrayList();
        string[][] 프로젝트유형;
        double Qh_max;
        public HeatingSystem()
        {
            InitializeComponent();
            this.Font = new Font(UTIL.Families[0], 9.75F, FontStyle.Regular);
            string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "메뉴아이콘", "하위메뉴아이콘", "하위메뉴명 = '난방시스템'");
            if (Image.Length > 0)
            {
                Icon_pictureBox.Load(Program.gPath + Image[0][0]);
                Icon_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호");
            if (프로젝트유형.Length > 0)
            {
                if (프로젝트유형[0][0] == "1")
                {
                    radioButton1.Checked = true;
                    radioButton3.Enabled = false;
                    radioButton4.Enabled = false;
                }
                else if (프로젝트유형[0][0] == "4")
                {
                    radioButton1.Enabled = false;
                    radioButton3.Enabled = true;
                    radioButton4.Enabled = false;
                }
            }
            //복합설비 콤보박스  
            Complex_comboBox.Items.Clear();
            Complex_comboBox.Items.Add("단일설비가동");
            Complex_comboBox.Items.Add("복합설비가동");
            Complex_comboBox.SelectedIndex = 0;

            //설치위치 콤보박스
            SystemLoacation_comboBox.Items.Clear();
            SystemLoacation_comboBox.Items.Add("단열외피 내부");
            SystemLoacation_comboBox.Items.Add("단열외피 외부");
            SystemLoacation_comboBox.Items.Add("외기");
            SystemLoacation_comboBox.SelectedIndex = 1;

            //공급온도/환수온도 콤보박스
            SLRL_comboBox.Items.Clear();
            SLRL_comboBox.Items.AddRange(new string[] { "고온수(70/55)", "중온수(55/45)", "저온수(35/28)", "직접입력", "해당없음" });
            SLRL_comboBox.SelectedIndex = 4;

            //설비유형 콤보박스
            MainSystem_comboBox.Items.Clear();
            Sub1System_comboBox.Items.Clear();
            Sub2System_comboBox.Items.Clear();
            for (int i = 0; i < SystemType.Length; i++)
            {
                MainSystem_comboBox.Items.Add(SystemType[i]);
                Sub1System_comboBox.Items.Add(SystemType[i]);
                Sub2System_comboBox.Items.Add(SystemType[i]);
            }
            MainSystem_comboBox.SelectedIndex = 0;
            //축열 유무 콤보박스
            StorageUse_comboBox.Items.Clear();
            StorageUse_comboBox.Items.Add("축열탱크 없음");
            StorageUse_comboBox.Items.Add("축열탱크 있음");
            StorageUse_comboBox.SelectedIndex = 0;
            //축열펌프 유무 콤보박스
            StoragePump_comboBox.Items.Clear();
            StoragePump_comboBox.Items.Add("펌프 없음");
            StoragePump_comboBox.Items.Add("표준값");
            StoragePump_comboBox.Items.Add("장비일람표");
            StoragePump_comboBox.SelectedIndex = 0;
            //축열탱크설치위치 콤보박스
            Slocation_ComboBox.Items.Clear();
            Slocation_ComboBox.Items.Add("생산설비와 동일실");
            Slocation_ComboBox.Items.Add("생산설비와 다른실");
            Slocation_ComboBox.SelectedIndex = 0;
            //펌프 유무 콤보박스 
            PumpUse_comboBox.Items.Clear();
            PumpUse_comboBox.Items.Add("펌프 있음");
            PumpUse_comboBox.Items.Add("설비내장_유량밸런스적용");
            PumpUse_comboBox.Items.Add("설비내장_유량밸런스미적용");
            PumpUse_comboBox.Items.Add("펌프없음");
            PumpUse_comboBox.SelectedIndex = 1;
            //펌프 방식 콤보박스
            PumpMethod_comboBox.Items.Clear();
            PumpMethod_comboBox.Items.Add("1차펌프");
            PumpMethod_comboBox.Items.Add("1차폐회로+2차펌프");
            //펌프 방식 콤보박스
            GPumpMethod_comboBox.Items.Clear();
            GPumpMethod_comboBox.Items.Add("1차펌프");
            GPumpMethod_comboBox.Items.Add("1차폐회로+2차펌프");

            //공급설비 콤보박스
            ce1Type_comboBox.Items.Clear();
            ce2Type_comboBox.Items.Clear();
            string[] ceType = Load_UserCE();
            for (int i = 0; i < ceType.GetLength(0); i++) //구분으로 대류형, 방열기형, 구조체일체형...
            {
                ce1Type_comboBox.Items.Add(ceType[i]);
                ce2Type_comboBox.Items.Add(ceType[i]);
            }
            string[][] valveType = Program.DB.getValue_SameCheck(DB.type.BaseDB_Heating, "공급설비온도차", "제어유형", "구분= '유량밸런스' or 온도차='Dtheta_hydr'");
            for (int i = 0; i < valveType.Length; i++)
            {
                hydr1_ComboBox.Items.Add(valveType[i][0]);
                hydr2_ComboBox.Items.Add(valveType[i][0]);
            }
            label20.Text = "면적 [m" + Program.UTIL.Subscript(2, true) + "]";
            DistpictureBox.Parent = ImagePanel;
            SyspictureBox.Parent = DistpictureBox;
            SourcepictureBox.Parent = DistpictureBox;
            SubDistpictureBox.Parent = DistpictureBox;
            SubDist2pictureBox.Parent = DistpictureBox;
            SubsyspictureBox.Parent = SubDistpictureBox;
            SubsourcepictureBox.Parent = SubDistpictureBox;
            StopictureBox.Parent = DistpictureBox;
            stopumppictureBox.Parent = DistpictureBox;
            pumppictureBox.Parent = DistpictureBox;
            ce1_pictureBox.Parent = DistpictureBox;
            ce2_pictureBox.Parent = DistpictureBox;
            ce3_pictureBox.Parent = DistpictureBox;
            //분배열손실 추가항목
            PipeInsD_ComboBox.Items.AddRange(new string[] { "표준", "직접" });
            SPipeInsD_ComboBox.Items.AddRange(new string[] { "표준", "직접" });
            controllabel.Visible = false;
            controlComboBox.Visible = false;
        }
        private string[] Load_UserCE()
        {
            string[][] Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "User_ce", "구분", "난방냉방= '난방' or 난방냉방='냉난방'");
            string[] ce = new string[Value.Length];
            for (int i = 0; i < Value.Length; i++)
            {
                ce[i] = Value[i][0]; // 구분
            }
            return ce;
        }
        private string[] Load_roomauto()
        {
            string[] d = new string[1];
            return d;
        }
        private void GeneralPanel_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            ControlPaint.DrawBorder(e.Graphics, p.DisplayRectangle, System.Drawing.SystemColors.Control, ButtonBorderStyle.Solid);
        }
        private void panel4_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            ControlPaint.DrawBorder(e.Graphics, p.DisplayRectangle, System.Drawing.SystemColors.Control, ButtonBorderStyle.Solid);
        }
        private void Name_textBox_TextChanged(object sender, EventArgs e)
        {
            if (Name_textBox.Text != null)
            {
                Name = Name_textBox.Text.ToString();
            }
        }
        #region 존
        private void Zone_button_Click(object sender, EventArgs e)
        {
            Heating_Zone heatingzone = new Heating_Zone(Num, SelectZone_nonsplit);
            DialogResult result = heatingzone.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heatingzone.SelectZone != null)
                {
                    SelectZone_nonsplit = heatingzone.SelectZone;
                    Split_Zone(heatingzone.SelectZone);
                    //Calc_Pipe();
                }
            }
        }

        private void AHU_button_Click(object sender, EventArgs e)
        {
            Heating_AHU heatingahu = new Heating_AHU(Num, SelectAHU_nonsplit);
            DialogResult result = heatingahu.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heatingahu.SelectAHU != null)
                {
                    SelectAHU_nonsplit = heatingahu.SelectAHU;
                    Split_AHU(heatingahu.SelectAHU);
                    //Calc_Pipe();
                    //Load_ceCAV();
                }
            }
        }
        private void Split_Zone(String nonSplit)
        {
            String 내용;
            ZoneArea = 0;
            if (nonSplit != null)
            {
                if (nonSplit.Contains("+"))
                {
                    string[] token = nonSplit.Split('+');
                    SelectZone_split.Clear();
                    foreach (var item in token)
                    {
                        SelectZone_split.Add(item.ToString());
                    }
                    내용 = SelectZone_split[0].ToString() + " 외 " + (SelectZone_split.Count - 1).ToString() + "개";
                }
                else
                {
                    SelectZone_split.Clear();
                    SelectZone_split.Add(nonSplit);
                    내용 = SelectZone_split[0].ToString();
                }
                Zone_textBox.Text = 내용;

                if (SelectZone_split.Count > 0 && SelectZone_split[0] != "")
                {
                    double Qba = 0, Qmax = 0, Area = 0;
                    for (int a = 0; a < SelectZone_split.Count; a++)
                    {
                        string[][] 요구량 = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Zone_52016_Result", "Qb_a, Q_max", "존번호 ='" + SelectZone_split[a].ToString() + "' AND 난방_냉방 = '난방'");
                        if (요구량.Length > 0)
                        {
                            Qba += Program.UTIL.ToDoubleOrZero(요구량[0][0]);
                            Qmax += Program.UTIL.ToDoubleOrZero(요구량[0][1]) / 1000;
                            Qh_max = Qmax;
                        }
                        string[][] Value = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적", "존번호 ='" + SelectZone_split[a].ToString() + "'");
                        if (Value.Length > 0)
                        {
                            Area += Program.UTIL.ToDoubleOrZero(Value[0][0]);
                        }
                    }
                    Zone_Qba_textBox.Text = string.Empty;
                    Zone_Qba_textBox.Text = Qba.ToString();
                    Program.UTIL.textBox_doubleComa(Zone_Qba_textBox, true, 0);
                    Zone_Qmax_textBox.Text = string.Empty;
                    Zone_Qmax_textBox.Text = Qmax.ToString();
                    Program.UTIL.textBox_doubleComa(Zone_Qmax_textBox, true, 2);
                    Zone_Area_textBox.Text = string.Empty;
                    Zone_Area_textBox.Text = Area.ToString();
                    Program.UTIL.textBox_doubleComa(Zone_Area_textBox, true, 2);
                    ZoneArea = Area;
                }
            }
            else { 내용 = ""; }
        }

        private void Split_AHU(String nonSplit)
        {
            String 내용;
            AhuArea = 0;
            if (nonSplit != null)
            {
                if (nonSplit.Contains("+"))
                {
                    string[] token = nonSplit.Split('+');
                    SelectAHU_split.Clear();
                    foreach (var item in token)
                    {
                        SelectAHU_split.Add(item.ToString());
                    }
                    내용 = SelectAHU_split[0].ToString() + " 외 " + (SelectAHU_split.Count - 1).ToString() + "개";
                }
                else
                {
                    SelectAHU_split.Clear();
                    SelectAHU_split.Add(nonSplit);
                    내용 = SelectAHU_split[0].ToString();
                }
                AHU_textBox.Text = 내용;

                if (SelectAHU_split.Count > 0 && SelectAHU_split[0] != "")
                {
                    double Qba = 0, Qmax = 0, Area = 0;
                    for (int a = 0; a < SelectAHU_split.Count; a++)
                    {
                        for (int mth = 0; mth < 12; mth++)
                        {
                            string[][] 요구량 = Program.DB.getValue(DB.type.ProjDB, "AHUSystem_Result", "공조요구량", "번호 ='" + SelectAHU_split[a].ToString() + "' And 난방_냉방 = '난방' And 월 = '" + (mth + 1).ToString() + "월'");
                            if (요구량.Length > 0)
                            {
                                Qba += Program.UTIL.ToDoubleOrZero(요구량[0][0]);
                            }
                        }
                        //string[][] 부하 = Program.DB.getValue(DB.type.ProjDB, "AHUSystem_Result", "Qmax_tot", "번호 ='" + SelectAHU_split[a].ToString() + "' And 난방_냉방 = '난방' And 월 = '1월'");
                        //if (부하.Length > 0)
                        //{
                        //    Qmax += Program.UTIL.ToDoubleOrZero(부하[0][0]) / 1000;
                        //    Qh_max = Qmax;
                        //}=
                        string[][] Value = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적,존번호", "선택열회수기 ='" + SelectAHU_split[a].ToString() + "'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            string[][] 부하 = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Zone_52016_Result", "Q_max", "존번호 ='" + Value[k][1].ToString() + "' AND 난방_냉방 = '난방'");
                            if (부하.Length > 0)
                            {
                                Qmax += Program.UTIL.ToDoubleOrZero(부하[0][0]) / 1000;
                                Qh_max = Qmax;
                            }
                            Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        }
                    }
                    AHU_Qba_textBox.Text = string.Empty;
                    AHU_Qba_textBox.Text = Qba.ToString();
                    Program.UTIL.textBox_doubleComa(AHU_Qba_textBox, true, 0);
                    AHU_Qmax_textBox.Text = string.Empty;
                    AHU_Qmax_textBox.Text = Qmax.ToString();
                    Program.UTIL.textBox_doubleComa(AHU_Qmax_textBox, true, 2);
                    AHU_Area_textBox.Text = string.Empty;
                    AHU_Area_textBox.Text = Area.ToString();
                    Program.UTIL.textBox_doubleComa(AHU_Area_textBox, true, 2);
                    AhuArea = Area;
                }
            }
            else { 내용 = ""; }
        }
        #endregion

        #region 생산
        /////////////////////////////////////////////////////생산////////////////////////////////////////////////////////////////////

        private void SystemLoacation_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SystemLoacation_comboBox.SelectedItem != null)
            {
                SystemLoacation = SystemLoacation_comboBox.SelectedItem.ToString();
            }
            else
            {
                SystemLoacation = null;
            }
        }
        private void SLRL_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SLRL_comboBox.SelectedItem != null)
            {
                SLRL = SLRL_comboBox.SelectedItem.ToString();
                if (SLRL == "해당없음")
                {
                    theta_panel.Visible = false;
                }
                else if (SLRL == "고온수(70/55)")
                {
                    theta_panel.Visible = true;
                    theta_flw_textBox.Text = "70";
                    theta_ret_textBox.Text = "55";
                }
                else if (SLRL == "중온수(55/45)")
                {
                    theta_panel.Visible = true;
                    theta_flw_textBox.Text = "55";
                    theta_ret_textBox.Text = "45";
                }
                else if (SLRL == "저온수(35/28)")
                {
                    theta_panel.Visible = true;
                    theta_flw_textBox.Text = "35";
                    theta_ret_textBox.Text = "28";
                }
                else
                {
                    theta_panel.Visible = true;
                    theta_flw_textBox.Text = "";
                    theta_ret_textBox.Text = "";
                }

            }
            else
            {
                SLRL = null;
                theta_panel.Visible = false;
            }
        }
        private void Complex_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Complex_comboBox.SelectedItem != null)
            {
                Complex = Complex_comboBox.SelectedItem.ToString();
                ChangeVisble_Complex(Complex);
            }
            else
            {
                Complex = null;
            }
        }
        private void ChangeVisble_Complex(String Complex)
        {
            if (Complex != "복합설비가동")
            {
                Sub1System_label.Visible = false;
                Sub2System_label.Visible = false;
                Sub1System_comboBox.Visible = false;
                Sub2System_comboBox.Visible = false;
                Sub1UserList_Label.Visible = false;
                Sub2UserList_Label.Visible = false;
                Sub1UserList_textBox.Visible = false;
                Sub2UserList_textBox.Visible = false;
                Sub1UserList_button.Visible = false;
                Sub2UserList_button.Visible = false;

                SubDistpictureBox.Visible = false;
                SubDist2pictureBox.Visible = false;
                SubsyspictureBox.Visible = false;
                SubsourcepictureBox.Visible = false;
            }
            else
            {
                Sub1System_label.Visible = true;
                //Sub2System_label.Visible = true;
                Sub1System_comboBox.Visible = true;
                Sub1System_comboBox.Text = null;

                //Sub2System_comboBox.Visible = true;
                Sub1UserList_Label.Visible = true;
                //Sub2UserList_Label.Visible = true;
                Sub1UserList_textBox.Visible = true;
                //Sub2UserList_textBox.Visible = true;
                Sub1UserList_button.Visible = true;
                //Sub2UserList_button.Visible = true;
            }
        }
        private void MainSystem_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {

            if (MainSystem_comboBox.SelectedItem != null)
            {
                if (MainSystem != null && MainSystem != "보일러" && MainSystem != MainSystem_comboBox.SelectedItem.ToString())
                {
                    MessageBox.Show("기존 선택한 설비는 삭제하세요.");
                }
                MainSystem = MainSystem_comboBox.SelectedItem.ToString();
                LoadImage();
                MainSystemImage(MainSystem, "신규");
                LoadtabPage(MainSystem);
                if (MainSystem == Sub1System)
                {
                    MessageBox.Show("이미 Sub1설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }
                else if (MainSystem == Sub2System)
                {
                    MessageBox.Show("이미 Sub2설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }

                HeatSourceImage(MainSystem, "신규");
            }
            else
            {
                MainSystem = null;
            }
        }

        private void SubSystem1_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Sub1System_comboBox.SelectedItem != null)
            {
                Sub1System = Sub1System_comboBox.SelectedItem.ToString();
                LoadtabPage(Sub1System);

                if (Sub1System == MainSystem)
                {
                    MessageBox.Show("이미 Main설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }
                else if (Sub1System == Sub2System)
                {
                    MessageBox.Show("이미 Sub2설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }

                SubDist();
                SubSystemImage(Sub1System, "신규"); //서브설비
                SubSourceImage(Sub1System, "신규"); //서브열원
            }
            else
            {
                Sub1System = null;
                SubDistpictureBox.Visible = false;
                SubDist2pictureBox.Visible = false;
                SubsyspictureBox.Visible = false;
                SubsourcepictureBox.Visible = false;
            }
        }

        private void Sub2System_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Sub2System_comboBox.SelectedItem != null)
            {
                if (Sub2System != null && Sub2System != Sub2System_comboBox.SelectedItem.ToString())
                {
                    MessageBox.Show("기존 선택한 설비는 삭제하세요.");
                }
                Sub2System = Sub2System_comboBox.SelectedItem.ToString();
                LoadtabPage(Sub2System);

                if (Sub2System == MainSystem)
                {
                    MessageBox.Show("이미 Main설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }
                else if (Sub2System == Sub1System)
                {
                    MessageBox.Show("이미 Sub1설비로 선택되어 있습니다. 다른 설비를 선택하세요.");
                }
                if (Sub2System == "지열 히트펌프" || Sub2System == "지하수 히트펌프")
                { HeatSourceImage("지열", "신규"); }
                else if (Sub2System == "지역난방")
                { HeatSourceImage("지역난방", "신규"); }
                else if (Sub2System == "태양열시스템")
                { HeatSourceImage("태양열시스템", "신규"); }
                else if (Sub2System == "연료전지")
                { HeatSourceImage("연료전지", "신규"); }
                else
                { HeatSourceImage(null, "신규"); }
            }
            else
            {
                Sub2System = null;
            }
        }

        private void MainUserList_button_Click(object sender, EventArgs e)
        {
            if (MainSystem == "보일러")
            {
                Load_BoilerForm();
                Pipe_panel.Visible = true;
                Pipe_dataGridView.Visible = true;
            }
            else if (MainSystem == "외기 히트펌프" || MainSystem == "지열 히트펌프" || MainSystem == "지하수 히트펌프" || MainSystem == "태양열 융합 히트펌프")
            {
                Load_HPForm(MainSystem);
                if (HeatS_type == "수방식")
                {
                    Pipe_panel.Visible = true;
                    Pipe_dataGridView.Visible = true;
                }
            }
            else if (MainSystem == "태양열시스템")
            {
                Load_SolarForm();
                Pipe_panel.Visible = true;
                Pipe_dataGridView.Visible = true;
            }
            else if (MainSystem == "연료전지")
            {
                Load_FCForm();
                Pipe_panel.Visible = true;
                Pipe_dataGridView.Visible = true;
            }
            else if (MainSystem == "흡수식온수기")
            {
                Load_ASForm();
                Pipe_panel.Visible = true;
                Pipe_dataGridView.Visible = true;
            }
            else if (MainSystem == "지역난방")
            {
                Load_DHForm();
                Pipe_panel.Visible = true;
                Pipe_dataGridView.Visible = true;
            }

        }

        private void Sub1UserList_button_Click(object sender, EventArgs e)
        {
            if (Sub1System == "보일러")
            {
                Load_BoilerForm();
            }
            else if (Sub1System == "외기 히트펌프" || Sub1System == "지열 히트펌프" || Sub1System == "지하수 히트펌프" || Sub1System == "태양열 융합 히트펌프")
            {
                Load_HPForm(Sub1System);
            }
            else if (Sub1System == "태양열시스템")
            {
                Load_SolarForm();
            }
            else if (Sub1System == "연료전지")
            {
                Load_FCForm();
            }
            else if (Sub1System == "흡수식온수기")
            {
                Load_ASForm();
            }
            else if (Sub1System == "지역난방")
            {
                Load_DHForm();
            }
        }

        private void Sub2UserList_button_Click(object sender, EventArgs e)
        {
            if (Sub2System == "보일러")
            {
                Load_BoilerForm();
            }
            else if (Sub2System == "외기 히트펌프" || Sub2System == "지열 히트펌프" || Sub2System == "지하수 히트펌프" || Sub2System == "태양열 융합 히트펌프")
            {
                Load_HPForm(Sub2System);
            }
            else if (Sub2System == "태양열시스템")
            {
                Load_SolarForm();
            }
            else if (Sub2System == "연료전지")
            {
                Load_FCForm();
            }
            else if (Sub2System == "흡수식온수기")
            {
                Load_ASForm();
            }
            else if (Sub2System == "지역난방")
            {
                Load_DHForm();
            }
        }

        private void LoadtabPage(String System)
        {
            if (System == "보일러")
            {
                tabControl.SelectedTab = tabControl.TabPages["Boiler_tabPage"];
            }
            else if (System == "외기 히트펌프" || System == "지열 히트펌프" || System == "지하수 히트펌프" || System == "태양열 융합 히트펌프")
            {
                tabControl.SelectedTab = tabControl.TabPages["HP_tabPage"];
            }
            else if (System == "흡수식온수기")
            {
                tabControl.SelectedTab = tabControl.TabPages["AS_tabPage"];
            }
            else if (System == "지역난방")
            {
                tabControl.SelectedTab = tabControl.TabPages["DH_tabPage"];
            }
            else if (System == "태양열시스템")
            {
                tabControl.SelectedTab = tabControl.TabPages["Solar_tabPage"];
            }
            else if (System == "연료전지")
            {
                tabControl.SelectedTab = tabControl.TabPages["FC_tabPage"];
            }
        }

        #endregion

        #region 보일러
        /////////////////////////////////////////////////////보일러////////////////////////////////////////////////////////////////////
        private void Load_BoilerForm()
        {
            // Heating_Boiler heating_Boiler = new Heating_Boiler(this);
            Heating_Boiler heating_Boiler = new Heating_Boiler("장비일람표 적용", SelectBoiler_nonsplit);
            DialogResult result = heating_Boiler.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heating_Boiler.SelectBoiler != null)
                {
                    SelectBoiler_nonsplit = heating_Boiler.SelectBoiler;
                    Split_Boiler(heating_Boiler.SelectBoiler);
                }
            }
        }

        private void Split_Boiler(String nonSplit)
        {
            String 내용 = null;
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    SelectBoiler_split.Clear();
                    foreach (var item in token)
                    {
                        SelectBoiler_split.Add(item.ToString());
                    }

                    string[][] BoilerName = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "명칭", "번호 = '" + SelectBoiler_split[0].ToString() + "'");
                    if (BoilerName.Length > 0)
                    { 내용 = BoilerName[0][0] + " 외 " + (SelectBoiler_split.Count - 1).ToString() + "개"; }
                }
                else
                {
                    SelectBoiler_split.Clear();
                    SelectBoiler_split.Add(nonSplit);
                    string[][] BoilerName = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "명칭", "번호 = '" + SelectBoiler_split[0].ToString() + "'");
                    if (BoilerName.Length > 0)
                    {
                        내용 = BoilerName[0][0];
                    }
                }

                if (MainSystem == "보일러")
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == "보일러")
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == "보일러")
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                Load_Boiler_Table();
            }
            else
            {
                내용 = "";
            }
        }

        private void Load_Boiler_Table()
        {
            Boiler_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn Boiler_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(Boiler_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            Boiler_dataGridView.Columns.Clear();
            Boiler_checkBoxColumn.HeaderText = "선택";
            Boiler_checkBoxColumn.Name = "check";
            Boiler_dataGridView.Columns.Add(Boiler_checkBoxColumn);
            Boiler_dataGridView.Columns.Add("A1", "번호");
            Boiler_dataGridView.Columns.Add("A2", "명칭");
            Boiler_dataGridView.Columns.Add("A3", "연료");
            Boiler_dataGridView.Columns.Add("A4", "Type");
            Boiler_dataGridView.Columns.Add("A5", "용량.[kW]");
            Boiler_dataGridView.Columns.Add("A6", "효율.전부하효율.[%]");
            Boiler_dataGridView.Columns.Add("A7", "효율.부분부하효율.[%]");
            Boiler_dataGridView.Columns.Add("A8", "소비전력.[W]");
            Boiler_dataGridView.Columns.Add("A9", "대기전력.[W]");
            Boiler_dataGridView.Columns.Add("A10", "대수.[EA]");
            Boiler_dataGridView.Columns[0].Width = 30;

            for (int n = 0; n < SelectBoiler_split.Count; n++)
            {
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "번호,명칭,연료,Type,용량,전부하효율,부분부하효율,소비전력,대기전력", "번호 = '" + SelectBoiler_split[n].ToString() + "'");
                if (User_Value.Length > 0)
                {
                    Boiler_dataGridView.Rows.Add();
                    int nRow = Boiler_dataGridView.Rows.Count - 1;
                    for (int k = 0; k < User_Value[0].Length; k++)
                    {
                        Boiler_dataGridView.Rows[nRow].Cells[k + 1].Value = User_Value[0][k];
                    }
                    Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, nRow, 5, 1);
                    Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, nRow, 6, 1);
                    Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, nRow, 7, 1);
                    Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, nRow, 8, 0);
                    Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, nRow, 9, 0);
                }
            }
        }

        private void NonSplit_BoilerNum()
        {
            if (Boiler_dataGridView.Rows.Count == 0)
            { BoilerNum_nonsplit = null; }
            else if (Boiler_dataGridView.Rows.Count == 1 && Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, 0, 10, 0) != null)
            { BoilerNum_nonsplit += (Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, 0, 10, 0)).ToString(); }
            else
            {
                int CheckNull = 0;
                for (int k = 0; k < Boiler_dataGridView.RowCount; k++)
                {
                    if (Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, k, 10, 0) == null)
                    {
                        CheckNull = CheckNull + 1;
                    }
                }
                if (CheckNull == 0)
                {
                    for (int k = 0; k < Boiler_dataGridView.RowCount; k++)
                    {
                        BoilerNum_nonsplit += (Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, k, 10, 0)).ToString() + "+";
                    }
                }
                else
                {
                    MessageBox.Show("보일러 대수를 모두 입력하세요.");
                }
            }
        }
        private void Split_BoilerNum(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList BoilerNum_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    BoilerNum_split.Clear();
                    foreach (var item in token)
                    {
                        BoilerNum_split.Add(item.ToString());
                    }
                    for (int k = 0; k < Boiler_dataGridView.Rows.Count; k++)
                    {
                        Boiler_dataGridView.Rows[k].Cells[10].Value = BoilerNum_split[k];
                        Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, k, 10, 0);
                    }
                }
                else
                {
                    if (Boiler_dataGridView.Rows.Count > 0)
                    {
                        Boiler_dataGridView.Rows[0].Cells[10].Value = nonSplit;
                        Program.UTIL.dataGridView_doubleComa(Boiler_dataGridView, 0, 10, 0);
                    }
                }
            }
            else { return; }

        }
        #endregion

        #region 태양열
        /////////////////////////////////////////////////////태양열////////////////////////////////////////////////////////////////////
        private void Load_SolarForm()
        {
            Heating_Solar heating_Solar = new Heating_Solar("장비일람표 적용", SelectSolar_nonsplit);
            DialogResult result = heating_Solar.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heating_Solar.SelectSolar != null)
                {
                    SelectSolar_nonsplit = heating_Solar.SelectSolar;
                    Split_Solar(heating_Solar.SelectSolar);
                }
            }
        }

        private void Split_Solar(String nonSplit)
        {
            String 내용 = null;
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    SelectSolar_split.Clear();
                    foreach (var item in token)
                    {
                        SelectSolar_split.Add(item.ToString());
                    }

                    string[][] SolarName = Program.DB.getValue(DB.type.ProjDB, "User_Solar", "명칭", "번호 = '" + SelectSolar_split[0].ToString() + "'");
                    if (SolarName.Length > 0)
                    { 내용 = SolarName[0][0] + " 외 " + (SelectSolar_split.Count - 1).ToString() + "개"; }
                }
                else
                {
                    SelectSolar_split.Clear();
                    SelectSolar_split.Add(nonSplit);
                    string[][] SolarName = Program.DB.getValue(DB.type.ProjDB, "User_Solar", "명칭", "번호 = '" + SelectSolar_split[0].ToString() + "'");
                    if (SolarName.Length > 0)
                    { 내용 = SolarName[0][0]; }
                }

                if (MainSystem == "태양열시스템")
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == "태양열시스템")
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == "태양열시스템")
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                Load_Solar_Table();
            }
            else
            {
                내용 = "";
            }
        }

        private void Load_Solar_Table()
        {
            Solar_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn Solar_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(Solar_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            Solar_dataGridView.Columns.Clear();
            Solar_checkBoxColumn.HeaderText = "선택";
            Solar_checkBoxColumn.Name = "check";
            Solar_dataGridView.Columns.Add(Solar_checkBoxColumn);
            Solar_dataGridView.Columns.Add("A1", "번호");
            Solar_dataGridView.Columns.Add("A2", "명칭");
            Solar_dataGridView.Columns.Add("A3", "모듈면적.A[m2]");
            Solar_dataGridView.Columns.Add("A4", "효율.ηo");
            Solar_dataGridView.Columns.Add("A5", "손실계수.1차.k1");
            Solar_dataGridView.Columns.Add("A6", "손실계수.2차.k2");
            Solar_dataGridView.Columns.Add("A7", "50°의 입사각.Khem(50֠)");
            Solar_dataGridView.Columns.Add("A8", "유효 열용량.C");
            Solar_dataGridView.Columns.Add("A9", "설치.모듈개수");
            Solar_dataGridView.Columns.Add("A10", "설치.방위");
            Solar_dataGridView.Columns.Add("A11", "설치.기울기");
            Solar_dataGridView.Columns[0].Width = 30;

            for (int n = 0; n < SelectSolar_split.Count; n++)
            {
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_Solar", "번호,명칭,모듈면적,효율,열손실계수1차,열손실계수2차,입사각50도,유효열용량", "번호 = '" + SelectSolar_split[n].ToString() + "'");
                if (User_Value.Length > 0)
                {
                    Solar_dataGridView.Rows.Add();
                    int nRow = Solar_dataGridView.Rows.Count - 1;
                    for (int k = 1; k < 9; k++)
                    {
                        Solar_dataGridView.Rows[nRow].Cells[k].Value = User_Value[0][k - 1];
                    }
                    DataGridViewComboBoxCell 방위comboBox = new DataGridViewComboBoxCell();
                    방위comboBox.Items.Add("수평");
                    방위comboBox.Items.Add("동");
                    방위comboBox.Items.Add("서");
                    방위comboBox.Items.Add("남");
                    방위comboBox.Items.Add("북");
                    방위comboBox.Items.Add("남동");
                    방위comboBox.Items.Add("남서");
                    방위comboBox.Items.Add("북동");
                    방위comboBox.Items.Add("북서");
                    Solar_dataGridView.Rows[nRow].Cells[10] = 방위comboBox;
                    DataGridViewComboBoxCell 기울기comboBox = new DataGridViewComboBoxCell();
                    기울기comboBox.Items.Add("0˚");
                    기울기comboBox.Items.Add("30˚");
                    기울기comboBox.Items.Add("45˚");
                    기울기comboBox.Items.Add("60˚");
                    기울기comboBox.Items.Add("90˚");
                    Solar_dataGridView.Rows[nRow].Cells[11] = 기울기comboBox;
                }
            }
        }

        private void NonSplit_Solar()
        {

            for (int k = 0; k < Solar_dataGridView.Rows.Count; k++)
            {

                if (Solar_dataGridView.Rows[k].Cells[9].Value == null || Solar_dataGridView.Rows[k].Cells[10].Value == null || Solar_dataGridView.Rows[k].Cells[11].Value == null)
                {
                    MessageBox.Show("태양열시스템의 모든 정보를 입력하세요.");
                    break;
                }
            }


            for (int k = 0; k < Solar_dataGridView.Rows.Count; k++)
            {
                if (Solar_dataGridView.Rows.Count == 1 && Solar_dataGridView.Rows[k].Cells[9].Value != null && Solar_dataGridView.Rows[k].Cells[10].Value != null && Solar_dataGridView.Rows[k].Cells[11].Value != null)
                {
                    SolarNum_nonsplit = Solar_dataGridView.Rows[k].Cells[9].Value.ToString();
                    SolarDirection_nonsplit = Solar_dataGridView.Rows[k].Cells[10].Value.ToString();
                    SolarDegree_nonsplit = Solar_dataGridView.Rows[k].Cells[11].Value.ToString();
                }
                else if (Solar_dataGridView.Rows[k].Cells[9].Value != null && Solar_dataGridView.Rows[k].Cells[10].Value != null && Solar_dataGridView.Rows[k].Cells[11].Value != null)
                {
                    SolarNum_nonsplit += Solar_dataGridView.Rows[k].Cells[9].Value.ToString() + "+";
                    SolarDirection_nonsplit += Solar_dataGridView.Rows[k].Cells[10].Value.ToString() + "+";
                    SolarDegree_nonsplit += Solar_dataGridView.Rows[k].Cells[11].Value.ToString() + "+";
                }
            }
        }
        private void Split_SolarNum(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList Solar_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    Solar_split.Clear();
                    foreach (var item in token)
                    {
                        Solar_split.Add(item.ToString());
                    }
                    for (int k = 0; k < Solar_dataGridView.Rows.Count; k++)
                    {
                        Solar_dataGridView.Rows[k].Cells[9].Value = Solar_split[k];
                    }
                }
                else
                {
                    if (Solar_dataGridView.Rows.Count > 0)
                    { Solar_dataGridView.Rows[0].Cells[9].Value = nonSplit; }
                }
            }
            else { return; }

        }
        private void Split_SolarDirection(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList Solar_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    Solar_split.Clear();
                    foreach (var item in token)
                    {
                        Solar_split.Add(item.ToString());
                    }
                    for (int k = 0; k < Solar_dataGridView.Rows.Count; k++)
                    {
                        Solar_dataGridView.Rows[k].Cells[10].Value = Solar_split[k];
                    }
                }
                else
                {
                    if (Solar_dataGridView.Rows.Count > 0)
                    { Solar_dataGridView.Rows[0].Cells[10].Value = nonSplit; }
                }
            }
            else { return; }

        }
        private void Split_SolarDegree(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList Solar_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    Solar_split.Clear();
                    foreach (var item in token)
                    {
                        Solar_split.Add(item.ToString());
                    }
                    for (int k = 0; k < Solar_dataGridView.Rows.Count; k++)
                    {
                        Solar_dataGridView.Rows[k].Cells[11].Value = Solar_split[k];
                    }
                }
                else
                {
                    if (Solar_dataGridView.Rows.Count > 0)
                    { Solar_dataGridView.Rows[0].Cells[11].Value = nonSplit; }
                }
            }
            else { return; }

        }

        #endregion

        #region 연료전지
        /////////////////////////////////////////////////////연료전지////////////////////////////////////////////////////////////////////
        private void Load_FCForm()
        {
            FC fcdb = new FC("장비일람표 적용", SelectSolar_nonsplit);
            DialogResult result = fcdb.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (fcdb.SelectFCnonsplit != null)
                {
                    SelectFC_nonsplit = fcdb.SelectFCnonsplit;
                    Split_FC(fcdb.SelectFCnonsplit);
                }
            }
        }

        private void Split_FC(String nonSplit)
        {
            String 내용 = null;
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    SelectFC_split.Clear();
                    foreach (var item in token)
                    {
                        SelectFC_split.Add(item.ToString());
                    }

                    string[][] FCName = Program.DB.getValue(DB.type.ProjDB, "User_FC", "명칭", "번호 = '" + SelectFC_split[0].ToString() + "'");
                    if (FCName.Length > 0)
                    { 내용 = FCName[0][0] + " 외 " + (SelectFC_split.Count - 1).ToString() + "개"; }
                }
                else
                {
                    SelectFC_split.Clear();
                    SelectFC_split.Add(nonSplit);
                    string[][] FCName = Program.DB.getValue(DB.type.ProjDB, "User_FC", "명칭", "번호 = '" + SelectFC_split[0].ToString() + "'");
                    if (FCName.Length > 0)
                    { 내용 = FCName[0][0]; }
                }

                if (MainSystem == "연료전지")
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == "연료전지")
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == "연료전지")
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                Load_FC_Table();
            }
            else
            {
                내용 = "";
            }
        }

        private void Load_FC_Table()
        {
            FC_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn FC_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(FC_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            FC_dataGridView.Columns.Clear();
            FC_checkBoxColumn.HeaderText = "선택";
            FC_checkBoxColumn.Name = "check";
            FC_dataGridView.Columns.Add(FC_checkBoxColumn);
            FC_dataGridView.Columns.Add("A1", "번호");
            FC_dataGridView.Columns.Add("A2", "명칭");
            FC_dataGridView.Columns.Add("A3", "연료");
            FC_dataGridView.Columns.Add("A4", "전기.출력.[kW]");
            FC_dataGridView.Columns.Add("A5", "전기.효율.[%]");
            FC_dataGridView.Columns.Add("A6", "열.출력.[kW]");
            FC_dataGridView.Columns.Add("A7", "열.효율.[%]");
            FC_dataGridView.Columns.Add("A8", "대수.[EA]");
            FC_dataGridView.Columns.Add("A9", "설치유형");
            FC_dataGridView.Columns.Add("A10", "생산유형");
            FC_dataGridView.Columns[0].Width = 30;

            for (int n = 0; n < SelectFC_split.Count; n++)
            {
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_FC", "번호,명칭,연료,전기출력,전기효율,열출력,열효율", "번호 = '" + SelectFC_split[n].ToString() + "'");
                if (User_Value.Length > 0)
                {
                    FC_dataGridView.Rows.Add();
                    int nRow = FC_dataGridView.Rows.Count - 1;
                    for (int k = 0; k < 7; k++)
                    {
                        FC_dataGridView.Rows[nRow].Cells[k + 1].Value = User_Value[0][k];
                    }

                    DataGridViewComboBoxCell 설치유형comboBox = new DataGridViewComboBoxCell();
                    설치유형comboBox.Items.Add("단독형");
                    설치유형comboBox.Items.Add("공동주택연계형");
                    FC_dataGridView.Rows[nRow].Cells[9] = 설치유형comboBox;
                    DataGridViewComboBoxCell 생산유형comboBox = new DataGridViewComboBoxCell();
                    생산유형comboBox.Items.Add("전기");
                    생산유형comboBox.Items.Add("전기와 열");
                    FC_dataGridView.Rows[nRow].Cells[10] = 생산유형comboBox;
                }
            }
        }

        private void NonSplit_FC()
        {

            for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
            {

                if (FC_dataGridView.Rows[k].Cells[8].Value == null)
                {
                    MessageBox.Show("연료전지의 모든 정보를 입력하세요.");
                    break;
                }
            }


            for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
            {
                if (FC_dataGridView.Rows.Count == 1 && FC_dataGridView.Rows[k].Cells[8].Value != null)
                {
                    FCNum_nonsplit = FC_dataGridView.Rows[k].Cells[8].Value.ToString();
                }
                else if (FC_dataGridView.Rows[k].Cells[8].Value != null)
                {
                    FCNum_nonsplit = FC_dataGridView.Rows[k].Cells[8].Value.ToString() + "+";
                }
            }
            for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
            {
                if (FC_dataGridView.Rows.Count == 1 && FC_dataGridView.Rows[k].Cells[9].Value != null)
                {
                    FCElecInstall_nonsplit = FC_dataGridView.Rows[k].Cells[9].Value.ToString();
                }
                else if (FC_dataGridView.Rows[k].Cells[9].Value != null)
                {
                    FCElecInstall_nonsplit += FC_dataGridView.Rows[k].Cells[9].Value.ToString() + "+";
                }
            }
            for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
            {
                if (FC_dataGridView.Rows.Count == 1 && FC_dataGridView.Rows[k].Cells[10].Value != null)
                {
                    FCElecHeat_nonsplit = FC_dataGridView.Rows[k].Cells[10].Value.ToString();
                }
                else if (FC_dataGridView.Rows[k].Cells[10].Value != null)
                {
                    FCElecHeat_nonsplit += FC_dataGridView.Rows[k].Cells[10].Value.ToString() + "+";
                }
            }
        }
        private void Split_FCNum(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList FC_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    FC_split.Clear();
                    foreach (var item in token)
                    {
                        FC_split.Add(item.ToString());
                    }
                    for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
                    {
                        FC_dataGridView.Rows[k].Cells[8].Value = FC_split[k];
                    }
                }
                else
                {
                    if (FC_dataGridView.Rows.Count > 0)
                    { FC_dataGridView.Rows[0].Cells[8].Value = nonSplit; }
                }
            }
            else { return; }

        }

        private void Split_FCElecInstall(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList FC_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    FC_split.Clear();
                    foreach (var item in token)
                    {
                        FC_split.Add(item.ToString());
                    }
                    for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
                    {
                        FC_dataGridView.Rows[k].Cells[9].Value = FC_split[k];
                    }
                }
                else
                {
                    if (FC_dataGridView.Rows.Count > 0)
                    { FC_dataGridView.Rows[0].Cells[9].Value = nonSplit; }
                }
            }
            else { return; }

        }

        private void Split_FCElecHeat(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList FC_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    FC_split.Clear();
                    foreach (var item in token)
                    {
                        FC_split.Add(item.ToString());
                    }
                    for (int k = 0; k < FC_dataGridView.Rows.Count; k++)
                    {
                        FC_dataGridView.Rows[k].Cells[10].Value = FC_split[k];
                    }
                }
                else
                {
                    if (FC_dataGridView.Rows.Count > 0)
                    { FC_dataGridView.Rows[0].Cells[10].Value = nonSplit; }
                }
            }
            else { return; }

        }

        #endregion

        #region 흡수식온수기
        /////////////////////////////////////////////////////흡수식온수기////////////////////////////////////////////////////////////////////
        private void Load_ASForm()
        {
            ABS_DB heating_AS = new ABS_DB("장비일람표 적용", SelectAS_nonsplit, "난방");
            DialogResult result = heating_AS.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heating_AS.SelectAS != null)
                {
                    SelectAS_nonsplit = heating_AS.SelectAS;
                    Split_AS(heating_AS.SelectAS);
                }
            }
        }

        private void Split_AS(String nonSplit)
        {
            String 내용 = null;
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    SelectAS_split.Clear();
                    foreach (var item in token)
                    {
                        SelectAS_split.Add(item.ToString());
                    }

                    string[][] ASName = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "번호", "번호 = '" + SelectAS_split[0].ToString() + "'");
                    if (ASName.Length > 0)
                    { 내용 = ASName[0][0] + " 외 " + (SelectAS_split.Count - 1).ToString() + "개"; }
                }
                else
                {
                    SelectAS_split.Clear();
                    SelectAS_split.Add(nonSplit);
                    string[][] ASName = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "번호", "번호 = '" + SelectAS_split[0].ToString() + "'");
                    if (ASName.Length > 0)
                    { 내용 = ASName[0][0]; }
                }

                if (MainSystem == "흡수식온수기")
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == "흡수식온수기")
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == "흡수식온수기")
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                Load_AS_Table();
            }
            else
            {
                내용 = "";
            }
        }

        private void Load_AS_Table()
        {
            AS_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn AS_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(AS_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            AS_dataGridView.Columns.Clear();
            AS_checkBoxColumn.HeaderText = "선택";
            AS_checkBoxColumn.Name = "check";
            AS_dataGridView.Columns.Add(AS_checkBoxColumn);
            AS_dataGridView.Columns.Add("A1", "번호");
            AS_dataGridView.Columns.Add("A2", "연료");
            AS_dataGridView.Columns.Add("A3", "난방.용량.[kW]");
            AS_dataGridView.Columns.Add("A4", "난방.성능.COP");
            AS_dataGridView.Columns.Add("A5", "온수.입구온도.[℃]");
            AS_dataGridView.Columns.Add("A6", "온수.출구온도.[℃]");
            AS_dataGridView.Columns.Add("A7", "대기전력.[W]");
            AS_dataGridView.Columns.Add("A8", "통합성능.[-]");
            AS_dataGridView.Columns.Add("A9", "대수.[EA]");
            AS_dataGridView.Columns[0].Width = 30;
            AS_dataGridView.Columns[8].Visible = false;

            for (int n = 0; n < SelectAS_split.Count; n++)
            {
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "번호,연료,난방용량,난방성능,온수입구온도,온수출구온도,대기전력,통합성능,대수", "번호 = '" + SelectAS_split[n].ToString() + "'");
                if (User_Value.Length > 0)
                {
                    AS_dataGridView.Rows.Add();
                    int nRow = AS_dataGridView.Rows.Count - 1;
                    for (int k = 1; k < 9; k++)
                    {
                        AS_dataGridView.Rows[nRow].Cells[k].Value = User_Value[0][k - 1];
                    }
                }
            }
        }

        private void NonSplit_AS()
        {

            for (int k = 0; k < AS_dataGridView.Rows.Count; k++)
            {

                if (AS_dataGridView.Rows[k].Cells[8].Value == null)
                {
                    MessageBox.Show("흡수식온수기 대수를 입력하세요.");
                    break;
                }
            }


            for (int k = 0; k < AS_dataGridView.Rows.Count; k++)
            {
                if (k == AS_dataGridView.Rows.Count - 1 && (Program.UTIL.dataGridView_doubleComa(AS_dataGridView, k, 9, 0)) != null)
                {
                    ASNum_nonsplit += (Program.UTIL.dataGridView_doubleComa(AS_dataGridView, k, 9, 0)).ToString();
                }
                else if ((Program.UTIL.dataGridView_doubleComa(AS_dataGridView, k, 9, 0)) != null)
                {
                    ASNum_nonsplit += (Program.UTIL.dataGridView_doubleComa(AS_dataGridView, k, 9, 0)).ToString() + "+";
                }
            }
        }
        private void Split_ASNum(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList AS_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    AS_split.Clear();
                    foreach (var item in token)
                    {
                        AS_split.Add(item.ToString());
                    }
                    for (int k = 0; k < AS_dataGridView.Rows.Count; k++)
                    {
                        AS_dataGridView.Rows[k].Cells[9].Value = AS_split[k];
                        Program.UTIL.dataGridView_doubleComa(AS_dataGridView, k, 9, 0);
                    }
                }
                else
                {
                    if (AS_dataGridView.Rows.Count > 0)
                    {
                        AS_dataGridView.Rows[0].Cells[9].Value = nonSplit;
                        Program.UTIL.dataGridView_doubleComa(AS_dataGridView, 0, 9, 0);
                    }
                }
            }
            else { return; }

        }

        #endregion

        #region 지역난방
        /////////////////////////////////////////////////////지역난방///////////////////////////////////////////////////////////////////
        private void Load_DHForm()
        {
            DH_DB heating_DH = new DH_DB("장비일람표 적용", SelectDH_nonsplit, "난방");
            DialogResult result = heating_DH.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heating_DH.SelectDH != null)
                {
                    SelectDH_nonsplit = heating_DH.SelectDH;
                    Split_DH(heating_DH.SelectDH);
                }
            }
        }

        private void Split_DH(String nonSplit)
        {
            String 내용 = null;
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    SelectDH_split.Clear();
                    foreach (var item in token)
                    {
                        SelectDH_split.Add(item.ToString());
                    }

                    string[][] DHName = Program.DB.getValue(DB.type.ProjDB, "User_DH", "명칭", "번호 = '" + SelectDH_split[0].ToString() + "'");
                    if (DHName.Length > 0)
                    { 내용 = DHName[0][0] + " 외 " + (SelectDH_split.Count - 1).ToString() + "개"; }
                }
                else
                {
                    SelectDH_split.Clear();
                    SelectDH_split.Add(nonSplit);
                    string[][] DHName = Program.DB.getValue(DB.type.ProjDB, "User_DH", "명칭", "번호 = '" + SelectDH_split[0].ToString() + "'");
                    if (DHName.Length > 0)
                    { 내용 = DHName[0][0]; }
                }

                if (MainSystem == "지역난방")
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == "지역난방")
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == "지역난방")
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                Load_DH_Table();
            }
            else
            {
                내용 = "";
            }
        }

        private void Load_DH_Table()
        {
            DH_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn DH_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(DH_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            DH_dataGridView.Columns.Clear();
            DH_checkBoxColumn.HeaderText = "선택";
            DH_checkBoxColumn.Name = "check";
            DH_dataGridView.Columns.Add(DH_checkBoxColumn);
            DH_dataGridView.Columns.Add("A1", "번호");
            DH_dataGridView.Columns.Add("A2", "명칭");
            DH_dataGridView.Columns.Add("A3", "용도");
            DH_dataGridView.Columns.Add("A4", "용량.[kW]");
            DH_dataGridView.Columns.Add("A5", "1차온도.공급온도.[℃]");
            DH_dataGridView.Columns.Add("A6", "1차온도.환수온도.[℃]");
            DH_dataGridView.Columns.Add("A7", "2차온도.공급온도.[℃]");
            DH_dataGridView.Columns.Add("A8", "2차온도.환수온도.[℃]");
            DH_dataGridView.Columns[0].Width = 30;

            for (int n = 0; n < SelectDH_split.Count; n++)
            {
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_DH", "번호,명칭,용도,용량,공급온도1차,환수온도1차,공급온도2차,환수온도2차", "번호 = '" + SelectDH_split[n].ToString() + "'");
                if (User_Value.Length > 0)
                {
                    DH_dataGridView.Rows.Add();
                    int nRow = DH_dataGridView.Rows.Count - 1;
                    for (int k = 1; k < 9; k++)
                    {
                        DH_dataGridView.Rows[nRow].Cells[k].Value = User_Value[0][k - 1];
                    }
                }

            }
        }


        #endregion

        #region 히트펌프
        /////////////////////////////////////////////////////히트펌프///////////////////////////////////////////////////////////////////
        private void Load_HPForm(String HeatSource)
        {
            // Heating_HP heating_HP = new Heating_HP(this);
            String nonsplit;
            if (HeatSource == "외기 히트펌프" || HeatSource == "태양열 융합 히트펌프")
            {
                nonsplit = SelectHP_nonsplit[0];
                AirHP_DB heating_HP = new AirHP_DB("장비일람표 적용", nonsplit);
                DialogResult result = heating_HP.ShowDialog();
                if (result == DialogResult.OK)
                {
                    if (heating_HP.SelectHP != null)
                    {
                        SelectHP_nonsplit[0] = heating_HP.SelectHP;

                        Split_HP(heating_HP.SelectHP, HeatSource);
                    }
                }
            }
            else if (HeatSource == "지열 히트펌프")
            {
                nonsplit = SelectHP_nonsplit[1];
                GroundHP_DB heating_HP = new GroundHP_DB("장비일람표 적용", nonsplit, HeatSource, "난방");
                DialogResult result = heating_HP.ShowDialog();
                if (result == DialogResult.OK)
                {
                    if (heating_HP.SelectHP != null)
                    {

                        SelectHP_nonsplit[1] = heating_HP.SelectHP;

                        Split_HP(heating_HP.SelectHP, HeatSource);
                    }
                }
            }
            else
            {
                nonsplit = SelectHP_nonsplit[2];
                GWHP_DB heating_HP = new GWHP_DB("장비일람표 적용", nonsplit, HeatSource);

                DialogResult result = heating_HP.ShowDialog();
                if (result == DialogResult.OK)
                {
                    if (heating_HP.SelectHP != null)
                    {
                        SelectHP_nonsplit[2] = heating_HP.SelectHP;

                        Split_HP(heating_HP.SelectHP, HeatSource);
                    }
                }
            }


        }
        private void Split_HP(String nonSplit, String HeatSource)
        {
            String 내용 = "";
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');

                    if (HeatSource == "지하수 히트펌프")
                    {
                        SelectGWHP_split.Clear();
                    }
                    else if (HeatSource == "지열 히트펌프")
                    {
                        SelectGroundHP_split.Clear();
                    }
                    else
                    {
                        SelectAirHP_split.Clear();
                    }

                    foreach (var item in token)
                    {
                        if (HeatSource == "지하수 히트펌프")
                        {
                            SelectGroundHP_split.Add(item.ToString());
                        }
                        else if (HeatSource == "지열 히트펌프")
                        {
                            SelectGroundHP_split.Add(item.ToString());
                        }
                        else
                        {
                            SelectAirHP_split.Add(item.ToString());
                        }
                    }
                    if (HeatSource == "지하수 히트펌프")
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "명칭,공급유형", "번호 = '" + SelectGWHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0] + " 외 " + (SelectGWHP_split.Count - 1).ToString() + "개";
                            HeatS_type = HPName[0][1];
                        }
                    }
                    else if (HeatSource == "지열 히트펌프")
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "명칭,공급유형", "번호 = '" + SelectGroundHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0] + " 외 " + (SelectGroundHP_split.Count - 1).ToString() + "개";
                            HeatS_type = HPName[0][1];
                        }
                    }
                    else
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "명칭,공급유형", "번호 = '" + SelectAirHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0] + " 외 " + (SelectAirHP_split.Count - 1).ToString() + "개";
                            HeatS_type = HPName[0][1];
                        }
                    }
                }
                else
                {
                    if (HeatSource == "지하수 히트펌프")
                    {
                        SelectGWHP_split.Clear();
                    }
                    else if (HeatSource == "지열 히트펌프")
                    {
                        SelectGroundHP_split.Clear();
                    }
                    else
                    {
                        SelectAirHP_split.Clear();
                    }

                    if (HeatSource == "지하수 히트펌프")
                    {
                        SelectGWHP_split.Add(nonSplit);
                    }
                    else if (HeatSource == "지열 히트펌프")
                    {
                        SelectGroundHP_split.Add(nonSplit);
                    }
                    else
                    {
                        SelectAirHP_split.Add(nonSplit);
                    }

                    if (HeatSource == "지하수 히트펌프")
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "명칭,공급유형", "번호 = '" + SelectGWHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0];
                            HeatS_type = HPName[0][1];
                        }
                        else { 내용 = ""; }
                    }
                    else if (HeatSource == "지열 히트펌프")
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "명칭,공급유형", "번호 = '" + SelectGroundHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0];
                            HeatS_type = HPName[0][1];
                        }
                        else { 내용 = ""; }
                    }
                    else
                    {
                        string[][] HPName = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "명칭,공급유형", "번호 = '" + SelectAirHP_split[0].ToString() + "'");
                        if (HPName.Length > 0)
                        {
                            내용 = HPName[0][0];
                            HeatS_type = HPName[0][1];
                        }
                        else { 내용 = ""; }
                    }

                }

                if (MainSystem == HeatSource)
                {
                    MainUserList_textBox.Text = 내용;
                }
                else if (Sub1System == HeatSource)
                {
                    Sub1UserList_textBox.Text = 내용;
                }
                else if (Sub2System == HeatSource)
                {
                    Sub2UserList_textBox.Text = 내용;
                }
                if (HP_dataGridView.Columns.Count == 0)
                {
                    create_HP_Table();
                }
                Load_HP_Table(HeatSource);

            }
            else
            {
                내용 = "";
            }
        }
        private void create_HP_Table()
        {
            HP_dataGridView.Visible = true;
            DataGridViewCheckBoxColumn HP_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(HP_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            HP_dataGridView.Columns.Clear();
            HP_checkBoxColumn.HeaderText = "선택";
            HP_checkBoxColumn.Name = "check";
            HP_dataGridView.Columns.Add(HP_checkBoxColumn);
            HP_dataGridView.Columns.Add("A1", "번호");
            HP_dataGridView.Columns.Add("A2", "명칭");
            HP_dataGridView.Columns.Add("A3", "연료");
            HP_dataGridView.Columns.Add("A4", "열원유형");
            HP_dataGridView.Columns.Add("A5", "공급유형");
            HP_dataGridView.Columns.Add("A6", "수직/수평");
            HP_dataGridView.Columns.Add("A7", "정격.용량.[kW]");
            HP_dataGridView.Columns.Add("A8", "정격.COP.[kW]");
            HP_dataGridView.Columns.Add("A9", "정격.소비전력.[kW]");
            HP_dataGridView.Columns.Add("A10", "등급2.용량.[kW]");
            HP_dataGridView.Columns.Add("A11", "등급2.COP.[kW]");
            HP_dataGridView.Columns.Add("A12", "등급2.소비전력.[kW]");
            HP_dataGridView.Columns.Add("A13", "공급방식");
            HP_dataGridView.Columns.Add("A14", "제어방식");
            HP_dataGridView.Columns.Add("A15", "대수.[EA]");
            HP_dataGridView.Columns[0].Width = 30;

        }
        private void Load_HP_Table(String HeatSource)
        {
            String source;
            if (HeatSource == "외기 히트펌프" || HeatSource == "태양열 융합 히트펌프") { source = "외기"; }
            else if (HeatSource == "지열 히트펌프") { source = "지열"; }
            else { source = "지하수"; }


            if (HeatSource == "지하수 히트펌프")
            {
                for (int k = 0; k < SelectGWHP_split.Count; k++)
                {
                    string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "번호,명칭,연료,공급유형,난방정격용량,난방정격COP,난방정격소비전력,난방등급2용량,난방등급2COP,난방등급2소비전력", "번호='" + SelectGWHP_split[k] + "'");
                    if (User_Value.Length > 0)
                    {
                        if (User_Value[0][3] == "직팽식")
                        {
                            HeatS_type = User_Value[0][3];
                        }
                        else HeatS_type = "수방식";

                        for (int n = 0; n < User_Value.Length; n++)
                        {
                            int nRow = HP_dataGridView.Rows.Count - 1;
                            for (int a = 0; a < 3; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 1].Value = User_Value[n][a];
                            }
                            HP_dataGridView.Rows[nRow].Cells[4].Value = source;
                            HP_dataGridView.Rows[nRow].Cells[5].Value = User_Value[n][3];
                            HP_dataGridView.Rows[nRow].Cells[6].Value = "-";
                            for (int a = 4; a < User_Value[0].Length; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 3].Value = User_Value[n][a];
                                Program.UTIL.dataGridView_doubleComa(HP_dataGridView, nRow, a + 3, 1);
                            }
                            DataGridViewComboBoxCell 공급방식comboBox = new DataGridViewComboBoxCell();
                            공급방식comboBox.Items.Add("일반");
                            공급방식comboBox.Items.Add("멀티분리형");
                            공급방식comboBox.Items.Add("VRF");
                            HP_dataGridView.Rows[nRow].Cells[13] = 공급방식comboBox;
                            DataGridViewComboBoxCell 제어방식comboBox = new DataGridViewComboBoxCell();
                            제어방식comboBox.Items.Add("ON/OFF제어");
                            제어방식comboBox.Items.Add("인버터제어");
                            HP_dataGridView.Rows[nRow].Cells[14] = 제어방식comboBox;
                        }
                    }
                }
            }
            else if (HeatSource == "지열 히트펌프")
            {
                for (int k = 0; k < SelectGroundHP_split.Count; k++)
                {
                    string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "번호,명칭,연료,공급유형,수직수평,난방정격용량,난방정격COP,난방정격소비전력,난방등급2용량,난방등급2COP,난방등급2소비전력", "번호='" + SelectGroundHP_split[k] + "'");
                    if (User_Value.Length > 0)
                    {
                        if (User_Value[0][3] == "직팽식")
                        {
                            HeatS_type = User_Value[0][3];
                        }
                        else HeatS_type = "수방식";

                        for (int n = 0; n < User_Value.Length; n++)
                        {

                            HP_dataGridView.Rows.Add();
                            int nRow = HP_dataGridView.Rows.Count - 1;
                            for (int a = 0; a < 3; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 1].Value = User_Value[n][a];
                            }
                            HP_dataGridView.Rows[nRow].Cells[4].Value = source;
                            HP_dataGridView.Rows[nRow].Cells[5].Value = User_Value[n][3];
                            HP_dataGridView.Rows[nRow].Cells[6].Value = User_Value[n][4];
                            for (int a = 5; a < User_Value[0].Length; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 2].Value = User_Value[n][a];
                                Program.UTIL.dataGridView_doubleComa(HP_dataGridView, nRow, a + 2, 1);
                            }
                            DataGridViewComboBoxCell 공급방식comboBox = new DataGridViewComboBoxCell();
                            공급방식comboBox.Items.Add("일반");
                            공급방식comboBox.Items.Add("멀티분리형");
                            공급방식comboBox.Items.Add("VRF");
                            HP_dataGridView.Rows[nRow].Cells[13] = 공급방식comboBox;
                            DataGridViewComboBoxCell 제어방식comboBox = new DataGridViewComboBoxCell();
                            제어방식comboBox.Items.Add("ON/OFF제어");
                            제어방식comboBox.Items.Add("인버터제어");
                            HP_dataGridView.Rows[nRow].Cells[14] = 제어방식comboBox;
                        }
                    }
                }
            }
            else
            {
                for (int k = 0; k < SelectAirHP_split.Count; k++)
                {
                    string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "번호,명칭,연료,공급유형,난방정격용량,난방정격COP,난방정격소비전력,한랭지용량,한랭지COP,한랭지소비전력", "번호='" + SelectAirHP_split[k] + "'");
                    if (User_Value.Length > 0)
                    {
                        if (User_Value[0][3] == "직팽식")
                        {
                            HeatS_type = User_Value[0][3];
                        }
                        else HeatS_type = "수방식";

                        for (int n = 0; n < User_Value.Length; n++)
                        {
                            HP_dataGridView.Rows.Add();
                            int nRow = HP_dataGridView.Rows.Count - 1;
                            for (int a = 0; a < 3; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 1].Value = User_Value[n][a];
                            }
                            HP_dataGridView.Rows[nRow].Cells[4].Value = source;
                            HP_dataGridView.Rows[nRow].Cells[5].Value = User_Value[n][3];
                            HP_dataGridView.Rows[nRow].Cells[6].Value = "-";
                            for (int a = 4; a < User_Value[0].Length; a++)
                            {
                                HP_dataGridView.Rows[nRow].Cells[a + 3].Value = User_Value[n][a];
                                Program.UTIL.dataGridView_doubleComa(HP_dataGridView, nRow, a + 3, 1);
                            }
                            DataGridViewComboBoxCell 공급방식comboBox = new DataGridViewComboBoxCell();
                            공급방식comboBox.Items.Add("일반");
                            공급방식comboBox.Items.Add("멀티분리형");
                            공급방식comboBox.Items.Add("VRF");
                            HP_dataGridView.Rows[nRow].Cells[13] = 공급방식comboBox;
                            DataGridViewComboBoxCell 제어방식comboBox = new DataGridViewComboBoxCell();
                            제어방식comboBox.Items.Add("ON/OFF제어");
                            제어방식comboBox.Items.Add("인버터제어");
                            HP_dataGridView.Rows[nRow].Cells[14] = 제어방식comboBox;
                        }
                    }
                }
            }
        }
        private void NonSplit_HP()
        {
            ArrayList index_외기 = new ArrayList(), index_지열 = new ArrayList(), index_지하수 = new ArrayList();
            index_외기.Clear(); index_지열.Clear(); index_지하수.Clear();

            for (int k = 0; k < HP_dataGridView.Rows.Count; k++)
            {
                if (HP_dataGridView.Rows[k].Cells[4].Value.ToString() == "외기")
                {
                    index_외기.Add(k);
                }
                else if (HP_dataGridView.Rows[k].Cells[4].Value.ToString() == "지열")
                {
                    index_지열.Add(k);
                }
                else
                {
                    index_지하수.Add(k);
                }

                if (HP_dataGridView.Rows[k].Cells[13].Value == null || HP_dataGridView.Rows[k].Cells[14].Value == null || HP_dataGridView.Rows[k].Cells[15].Value == null)
                {
                    MessageBox.Show("히트펌프의 모든 정보를 입력하세요.");
                    break;
                }
            }


            for (int k = 0; k < index_외기.Count; k++)
            {
                if (k == index_외기.Count - 1 && HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[0] += HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[13].Value.ToString();
                    HPControl_nonsplit[0] += HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[14].Value.ToString();
                    HPNum_nonsplit[0] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_외기[k]), 15, 0)).ToString();
                }
                else if (HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[0] += HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[13].Value.ToString() + "+";
                    HPControl_nonsplit[0] += HP_dataGridView.Rows[Convert.ToInt16(index_외기[k])].Cells[14].Value.ToString() + "+";
                    HPNum_nonsplit[0] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_외기[k]), 15, 0)).ToString() + "+";
                }
            }

            for (int k = 0; k < index_지열.Count; k++)
            {
                if (k == index_지열.Count - 1 && HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[1] += HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[13].Value.ToString();
                    HPControl_nonsplit[1] += HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[14].Value.ToString();
                    HPNum_nonsplit[1] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_지열[k]), 15, 0)).ToString();
                }
                else if (HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[1] += HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[13].Value.ToString() + "+";
                    HPControl_nonsplit[1] += HP_dataGridView.Rows[Convert.ToInt16(index_지열[k])].Cells[14].Value.ToString() + "+";
                    HPNum_nonsplit[1] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_지열[k]), 15, 0)).ToString() + "+";
                }
            }

            for (int k = 0; k < index_지하수.Count; k++)
            {
                if (k == index_지하수.Count - 1 && HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[2] += HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[13].Value.ToString();
                    HPControl_nonsplit[2] += HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[14].Value.ToString();
                    HPNum_nonsplit[2] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_지하수[k]), 15, 0)).ToString();
                }
                else if (HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[13].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[14].Value != null && HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[15].Value != null)
                {
                    HPSupply_nonsplit[2] += HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[13].Value.ToString() + "+";
                    HPControl_nonsplit[2] += HP_dataGridView.Rows[Convert.ToInt16(index_지하수[k])].Cells[14].Value.ToString() + "+";
                    HPNum_nonsplit[2] += (Program.UTIL.dataGridView_doubleComa(HP_dataGridView, Convert.ToInt16(index_지하수[k]), 15, 0)).ToString() + "+";
                }
            }
        }
        private void Split_HPSupply(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList HP_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    HP_split.Clear();
                    foreach (var item in token)
                    {
                        HP_split.Add(item.ToString());
                    }
                    for (int k = 0; k < HP_dataGridView.Rows.Count; k++)
                    {
                        HP_dataGridView.Rows[k].Cells[13].Value = HP_split[k];
                    }
                }
                else
                {
                    if (HP_dataGridView.Rows.Count > 0)
                    { HP_dataGridView.Rows[0].Cells[13].Value = nonSplit; }
                }
            }
            else { return; }

        }
        private void Split_HPControl(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList HP_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    HP_split.Clear();
                    foreach (var item in token)
                    {
                        HP_split.Add(item.ToString());
                    }
                    for (int k = 0; k < HP_dataGridView.Rows.Count; k++)
                    {
                        HP_dataGridView.Rows[k].Cells[14].Value = HP_split[k];
                    }
                }
                else
                {
                    if (HP_dataGridView.Rows.Count > 0)
                    { HP_dataGridView.Rows[0].Cells[14].Value = nonSplit; }
                }
            }
            else { return; }

        }
        private void Split_HPNum(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList HP_split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    HP_split.Clear();
                    foreach (var item in token)
                    {
                        HP_split.Add(item.ToString());
                    }
                    for (int k = 0; k < HP_dataGridView.Rows.Count; k++)
                    {
                        HP_dataGridView.Rows[k].Cells[15].Value = HP_split[k];
                        Program.UTIL.dataGridView_doubleComa(HP_dataGridView, k, 15, 0);
                    }
                }
                else
                {
                    if (HP_dataGridView.Rows.Count > 0)
                    {
                        HP_dataGridView.Rows[0].Cells[15].Value = nonSplit;
                        Program.UTIL.dataGridView_doubleComa(HP_dataGridView, 0, 15, 0);
                    }
                }
            }
            else { return; }

        }

        #endregion

        #region 저장
        /////////////////////////////////////////////////////저장////////////////////////////////////////////////////////////////////
        private void StorageUse_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (StorageUse_comboBox.SelectedItem != null)
            {
                StorageUse = StorageUse_comboBox.SelectedItem.ToString();
                if (StorageUse == "축열탱크 있음")
                {
                    Vs_label1.Visible = true;
                    Vs_textBox.Visible = true;
                    Vs_label2.Visible = true;
                    Pipe_panel.Visible = true;
                    Pipe_dataGridView.Visible = true;
                    Slocation_ComboBox.Visible = true;
                    Slocation_Label.Visible = true;
                }
                else
                {
                    Vs_label1.Visible = false;
                    Vs_textBox.Visible = false;
                    Vs_label2.Visible = false;
                    Slocation_ComboBox.Visible = false;
                    Slocation_Label.Visible = false;
                    StorageUseInstall = StorageUse;
                }
                StorageImage("신규");
            }
            else
            {
                Vs = 0;
            }
        }
        private void Slocation_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Slocation_ComboBox.SelectedItem != null)
            {
                StorageInstall = Slocation_ComboBox.SelectedItem.ToString();
                StorageUseInstall = StorageUse +"+"+ StorageInstall;
                if (StorageInstall == "생산설비와 다른실")
                {
                    SPipe_dataGridView.Visible = true;
                    SPipe_panel.Visible = true;
                    Create_Pipe_Table(SPipe_dataGridView);
                }
                else
                {
                    SPipe_dataGridView.Visible = false;
                    SPipe_panel.Visible = false;
                    //DB 지움
                    Program.DB.deleteValue(DB.type.ProjDB, "Distribution_Form", "번호 ='" + Num + "' AND 설비유형 = '난방저장'");
                }

            }

        }

        private void Vs_textBox_TextChanged(object sender, EventArgs e)
        {
            Vs = Program.UTIL.textBox_doubleComa(Vs_textBox, false, 3);
        }
        private void StoragePump_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (StoragePump_comboBox.SelectedItem != null)
            {
                StoragePumpUse = StoragePump_comboBox.SelectedItem.ToString();
                
                if (StoragePumpUse == "장비일람표")
                {
                    StoragePump_label.Visible = true;
                    StoragePump_textBox.Visible = true;
                    StoragePump_textBox.Text = null;
                    StoragePump_button.Visible = true;
                }
                else if(StoragePumpUse == "표준값")
                {
                    StoragePump_label.Visible = true;
                    StoragePump_textBox.Visible = true;
                    StoragePump_button.Visible = false;
                    double PumpPower = 40 + 0.03 * (ZoneArea+AhuArea);
                    StoragePump = string.Format("{0:F0}", PumpPower);
                    StoragePump_textBox.Text = StoragePump;
                }
                else if( StoragePumpUse =="펌프 없음")
                {
                    StoragePump_label.Visible = false;
                    StoragePump_textBox.Text = null;
                    StoragePump_textBox.Visible = false;
                    StoragePump_button.Visible = false;
                }
            }
            else
            {
                StoragePumpUse = null;
            }
            Stopump();
        }
        private void StoragePump_button_Click(object sender, EventArgs e)
        {
            Heating_Pump heating_pump = new Heating_Pump(StoragePump);
            DialogResult result = heating_pump.ShowDialog();
            if (result == DialogResult.OK)
            {
                if (heating_pump.SelectPump != null)
                {
                    StoragePump = heating_pump.SelectPump;
                    string[][] Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "동력", "번호 = '" + StoragePump + "'");
                    if (Value.Length > 0)
                    {
                        StoragePump_textBox.Text = Value[0][0].ToString();
                    }
                }
            }
        }
       #endregion

        #region 펌프
        /////////////////////////////////////////////////////분배////////////////////////////////////////////////////////////////////

        private void PumpUse_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {

            PumpUse = PumpUse_comboBox.SelectedItem?.ToString() ?? "";

            if (PumpUse == "펌프 있음")
            {
                controllabel.Visible = false;
                controlComboBox.Visible = false;

                PumpMethod_label.Visible = true;
                PumpMethod_comboBox.Visible = true;
                if ((MainSystem == "지열 히트펌프" || MainSystem == "지하수 히트펌프") || (Sub1System == "지열 히트펌프" || Sub1System == "지하수 히트펌프") || (Sub2System == "지열 히트펌프" || Sub2System == "지하수 히트펌프"))
                {
                    GPumpMethod_label.Visible = true;
                    GPumpMethod_comboBox.Visible = true;
                }
                Create_Pump_Table();
            }
            else if (PumpUse != "펌프없음")
            {
                if (MainSystem == "보일러")
                {
                    controllabel.Visible = true;
                    controlComboBox.Visible = true;

                    controlComboBox.Items.Clear();
                    controlComboBox.Items.Add("정속펌프(제어없음)");
                    controlComboBox.Items.Add("변속펌프(일정차압제어)");
                    controlComboBox.Items.Add("변속펌프(유량보상차압제어)");
                    controlComboBox.SelectedIndex = 1;

                    double Max = AHU_Qmax_textBox.Text == null || AHU_Qmax_textBox.Text.ToString() == "" ? 0 : Program.UTIL.ToDoubleOrZero(AHU_Qmax_textBox.Text.ToString());
                    Max = Zone_Qmax_textBox.Text == null || Zone_Qmax_textBox.Text.ToString() == "" ? Max + 0 : Max + Program.UTIL.ToDoubleOrZero(Zone_Qmax_textBox.Text.ToString());

                    double dtheta = 10;
                    string[][] v = Program.DB.getValue(DB.type.BaseDB_Heating, "공급환수온도", "공급온도,환수온도", "공급환수온도='" + SLRL + "'");
                    if (v.Length > 0)
                    {
                        dtheta = Program.UTIL.ToDoubleOrZero(v[0][0]) - Program.UTIL.ToDoubleOrZero(v[0][1]);
                    }
                    Pump1Volume = Max * 3600 / (dtheta * 4.18); //kg/h
                }
                PumpMethod_label.Visible = false;
                PumpMethod_comboBox.Visible = false;
                PumpMethod_comboBox.SelectedItem = null;

                GPumpMethod_label.Visible = false;
                GPumpMethod_comboBox.Visible = false;
                GPumpMethod_comboBox.SelectedItem = null;

                Pump_dataGridView.Columns.Clear();
                ChangeVisble_Pump(null);
            }
            else //펌프없음
            {
                PumpUse = "펌프없음";
                controllabel.Visible = false;
                controlComboBox.Visible = false;
                Pump_dataGridView.Visible = false;
                PumpMethod_label.Visible = false;
                PumpMethod_comboBox.Visible = false;
            }
            Dispump();
        }
        private void controlComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (PumpUse != null && PumpUse != "펌프 있음" && PumpUse_comboBox.SelectedItem != null && controlComboBox.SelectedItem != null)
            {
                PumpUse = PumpUse_comboBox.SelectedItem + "+" + controlComboBox.SelectedItem;
            }
        }



        private void PumpMethod_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (PumpMethod_comboBox.SelectedItem != null)
            {
                PumpMethod = PumpMethod_comboBox.SelectedItem.ToString();
                ChangeVisble_Pump(PumpMethod);
            }
            else
            {
                PumpMethod = null;
                ChangeVisble_Pump("");
            }
        }
        private void GPumpMethod_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (GPumpMethod_comboBox.SelectedItem != null)
            {
                GPumpMethod = GPumpMethod_comboBox.SelectedItem.ToString();
                ChangeVisble_GPump(GPumpMethod);
            }
            else
            {
                GPumpMethod = null;
                ChangeVisble_GPump("");
            }

        }
        private void ChangeVisble_Pump(String PumpMethod)
        {
            if (PumpMethod == "1차펌프")
            {
                Pump2 = null;
                Pump1_label.Visible = true;
                Pump1_textBox.Visible = true;
                Pump1_button.Visible = true;
                Pump2_label.Visible = false;
                Pump2_textBox.Visible = false;
                Pump2_button.Visible = false;
                Pump2 = null;
                Pump2_textBox.Text = null;
                if (Pump1 != null)
                {
                    if (Pump_dataGridView.Rows.Count == 0)
                    {
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(0, Pump1);
                    }
                    if (Pump_dataGridView.Rows.Count == 1)
                    { Load_Pump_Table(0, Pump1); }
                }
                if (Pump_dataGridView.Rows.Count == 2)
                { Pump_dataGridView.Rows.Remove(Pump_dataGridView.Rows[1]); }
            }
            else if (PumpMethod == "1차폐회로+2차펌프")
            {
                Pump1_label.Visible = true;
                Pump1_textBox.Visible = true;
                Pump1_button.Visible = true;
                Pump2_label.Visible = true;
                Pump2_textBox.Visible = true;
                Pump2_button.Visible = true;
                if (Pump1 != null && Pump2 != null)
                {
                    if (Pump_dataGridView.Rows.Count == 0)
                    {
                        Pump_dataGridView.Rows.Add();
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(0, Pump1);
                        Load_Pump_Table(1, Pump2);
                    }
                    else if (Pump_dataGridView.Rows.Count == 1)
                    {
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(0, Pump1);
                        Load_Pump_Table(1, Pump2);
                    }
                    else if (Pump_dataGridView.Rows.Count == 2)
                    {
                        Load_Pump_Table(0, Pump1);
                        Load_Pump_Table(1, Pump2);
                    }
                }
            }
            else
            {
                Pump1 = null;
                Pump2 = null;
                Pump1_label.Visible = false;
                Pump1_textBox.Visible = false;
                Pump1_button.Visible = false;
                Pump2_label.Visible = false;
                Pump2_textBox.Visible = false;
                Pump2_button.Visible = false;
                Pump2 = null;
                Pump1 = null;
                Pump2_textBox.Text = null;
                Pump1_textBox.Text = null;
                Pump_dataGridView.Rows.Clear();
            }
        }
        private void ChangeVisble_GPump(String PumpMethod)
        {
            if (PumpMethod == "1차펌프")
            {
                GPump2 = null;
                GPump1_label.Visible = true;
                GPump1_textBox.Visible = true;
                GPump1_button.Visible = true;
                GPump2_label.Visible = false;
                GPump2_textBox.Visible = false;
                GPump2_button.Visible = false;
                GPump2 = null;
                GPump2_textBox.Text = null;
                if (GPump1 != null)
                {
                    if (Pump_dataGridView.Rows.Count == 1)
                    {
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(1, GPump1);
                    }
                    if (Pump_dataGridView.Rows.Count == 2)
                    { Load_Pump_Table(1, GPump1); }
                }
                if (Pump_dataGridView.Rows.Count == 3)
                { Pump_dataGridView.Rows.Remove(Pump_dataGridView.Rows[2]); }
            }
            else if (PumpMethod == "1차폐회로+2차펌프")
            {
                GPump1_label.Visible = true;
                GPump1_textBox.Visible = true;
                GPump1_button.Visible = true;
                GPump2_label.Visible = true;
                GPump2_textBox.Visible = true;
                GPump2_button.Visible = true;
                if (GPump1 != null && GPump2 != null)
                {
                    if (Pump_dataGridView.Rows.Count == 1)
                    {
                        Pump_dataGridView.Rows.Add();
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(1, GPump1);
                        Load_Pump_Table(2, GPump2);
                    }
                    else if (Pump_dataGridView.Rows.Count == 2)
                    {
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(1, GPump1);
                        Load_Pump_Table(2, GPump2);
                    }
                    else if (Pump_dataGridView.Rows.Count == 3)
                    {
                        Load_Pump_Table(1, GPump1);
                        Load_Pump_Table(2, GPump2);
                    }
                    else if (Pump_dataGridView.Rows.Count == 4)
                    {
                        Load_Pump_Table(2, GPump1);
                        Load_Pump_Table(3, GPump2);
                    }
                }
            }
            else
            {
                GPump1 = null;
                GPump2 = null;
                GPump1_label.Visible = false;
                GPump1_textBox.Visible = false;
                GPump1_button.Visible = false;
                GPump2_label.Visible = false;
                GPump2_textBox.Visible = false;
                GPump2_button.Visible = false;
                GPump2 = null;
                GPump1 = null;
                GPump2_textBox.Text = null;
                GPump1_textBox.Text = null;
            }
        }
        private void Pump1_button_Click(object sender, EventArgs e)
        {
            if (Pump_dataGridView.Rows.Count == 0)
            {
                Pump_dataGridView.Rows.Add();
            }
            Heating_Pump heating_pump = new Heating_Pump(Pump1);
            DialogResult result = heating_pump.ShowDialog();
            if (result == DialogResult.OK)
            {
                Pump1 = heating_pump.SelectPump;
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + Pump1.ToString() + "'");
                if (Value.Length > 0)
                { Pump1_textBox.Text = Value[0][0]; }
                if (Pump_dataGridView.Rows.Count == 1)
                { Load_Pump_Table(0, Pump1); }
            }
        }
        private void Pump2_button_Click(object sender, EventArgs e)
        {
            if (Pump_dataGridView.Rows.Count == 1)
            {
                Pump_dataGridView.Rows.Add();
            }
            Heating_Pump heating_pump = new Heating_Pump(Pump2);
            DialogResult result = heating_pump.ShowDialog();
            if (result == DialogResult.OK)
            {
                Pump2 = heating_pump.SelectPump;
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + Pump2.ToString() + "'");
                if (Value.Length > 0)
                { Pump2_textBox.Text = Value[0][0]; }
                if (Pump_dataGridView.Rows.Count == 2)
                { Load_Pump_Table(1, Pump2); }
            }
        }
        private void GPump1_button_Click(object sender, EventArgs e)
        {
            if (Pump_dataGridView.Rows.Count == 1)
            {
                Pump_dataGridView.Rows.Add();
            }
            Heating_Pump heating_pump = new Heating_Pump(GPump1);
            DialogResult result = heating_pump.ShowDialog();
            if (result == DialogResult.OK)
            {
                GPump1 = heating_pump.SelectPump;
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + GPump1.ToString() + "'");
                if (Value.Length > 0)
                { GPump1_textBox.Text = Value[0][0]; }
                if (Pump_dataGridView.Rows.Count == 2)
                { Load_Pump_Table(1, GPump1); }
            }
        }
        private void Create_Pump_Table()
        {
            Pump_dataGridView.Columns.Clear();
            new StackedHeaderDecorator(Pump_dataGridView, DataGridViewAutoSizeColumnsMode.Fill);
            Pump_dataGridView.Columns.Add("A0", "구분");
            Pump_dataGridView.Columns.Add("A1", "펌프번호");
            Pump_dataGridView.Columns.Add("A2", "명칭");
            Pump_dataGridView.Columns.Add("A3", "종류");
            Pump_dataGridView.Columns.Add("A4", "B효율.[%]");
            Pump_dataGridView.Columns.Add("A5", "동력.[W]");
            Pump_dataGridView.Columns.Add("A6", "유량.[CMH]");
            Pump_dataGridView.Columns.Add("A7", "양정.[m]");
            Pump_dataGridView.Columns.Add("A8", "");
            Pump_dataGridView.Columns.Add("A9", "유량밸런스");
            Pump_dataGridView.Columns.Add("A10", "펌프 제어");
            Pump_dataGridView.Columns.Add("A11", "대수.[EA]");
            Pump_dataGridView.Columns[0].Width = 50;
            Pump_dataGridView.Columns[1].Width = 50;
            Pump_dataGridView.Columns[8].Width = 30;
            Pump_dataGridView.Columns[4].Visible = false;
            Pump_dataGridView.Columns[6].Visible = false;
            Pump_dataGridView.Columns[7].Visible = false;
            Pump_dataGridView.Columns[8].Visible = false;
            Pump_dataGridView.Visible = true;

        }
        private void Load_Pump_Table(int nRow, String PumpNum)
        {

            DataGridViewComboBoxCell 유량밸런스comboBox = new DataGridViewComboBoxCell();
            유량밸런스comboBox.Items.Add("유량밸런스있음");
            유량밸런스comboBox.Items.Add("유량밸런스없음");
            Pump_dataGridView.Rows[nRow].Cells[9] = 유량밸런스comboBox;

            DataGridViewComboBoxCell 제어comboBox = new DataGridViewComboBoxCell();
            제어comboBox.Items.Add("정속펌프(제어없음)");
            제어comboBox.Items.Add("변속펌프(일정차압제어)");
            제어comboBox.Items.Add("변속펌프(유량보상차압제어)");
            Pump_dataGridView.Rows[nRow].Cells[10] = 제어comboBox;

            string[][] Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "번호,명칭,종류,동력", "번호 = '" + PumpNum.ToString() + "'");
            if (Value.Length > 0)
            {
                for (int n = 0; n < Value.Length; n++)
                {

                    Pump_dataGridView.Rows[nRow].Cells[0].Value = nRow + 1;
                    Pump_dataGridView.Rows[nRow].Cells[1].Value = Value[0][0];
                    Pump_dataGridView.Rows[nRow].Cells[2].Value = Value[0][1];
                    Pump_dataGridView.Rows[nRow].Cells[3].Value = Value[0][2];
                    Pump_dataGridView.Rows[nRow].Cells[5].Value = Value[0][3];

                    Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, nRow, 5, 1);
                }
            }
        }
        private void Save_Pump()
        {
            if (Pump_dataGridView.Rows.Count == 0) { return; }
            for (int k = 0; k < Pump_dataGridView.Rows.Count; k++)
            {

                if (PumpMethod == "1차펌프")
                {
                    if (k == 0)
                    {
                        if (Pump_dataGridView.Rows[0].Cells[9].Value != null)
                        { Pump1Valve = Pump_dataGridView.Rows[0].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[0].Cells[10].Value != null)
                        { Pump1Control = Pump_dataGridView.Rows[0].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[0].Cells[11].Value != null)
                        { Pump1Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 0, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                    if (k == 1)
                    {
                        if (Pump_dataGridView.Rows[1].Cells[9].Value != null)
                        { GPump1Valve = Pump_dataGridView.Rows[1].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[1].Cells[10].Value != null)
                        { GPump1Control = Pump_dataGridView.Rows[1].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[1].Cells[11].Value != null)
                        { GPump1Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 1, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                    if (k == 2)
                    {
                        if (Pump_dataGridView.Rows[2].Cells[9].Value != null)
                        { GPump2Valve = Pump_dataGridView.Rows[1].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[2].Cells[10].Value != null)
                        { GPump2Control = Pump_dataGridView.Rows[1].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[2].Cells[11].Value != null)
                        { GPump2Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 2, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                }
                else
                {
                    if (k == 0)
                    {
                        if (Pump_dataGridView.Rows[0].Cells[9].Value != null)
                        { Pump1Valve = Pump_dataGridView.Rows[0].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[0].Cells[10].Value != null)
                        { Pump1Control = Pump_dataGridView.Rows[0].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[0].Cells[11].Value != null)
                        { Pump1Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 0, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                    if (k == 1)
                    {
                        if (Pump_dataGridView.Rows[1].Cells[9].Value != null)
                        { Pump2Valve = Pump_dataGridView.Rows[1].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[1].Cells[10].Value != null)
                        { Pump2Control = Pump_dataGridView.Rows[1].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[1].Cells[11].Value != null)
                        { Pump2Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 1, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                    if (k == 2)
                    {
                        if (Pump_dataGridView.Rows[2].Cells[9].Value != null)
                        { GPump1Valve = Pump_dataGridView.Rows[1].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[2].Cells[10].Value != null)
                        { GPump1Control = Pump_dataGridView.Rows[1].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[2].Cells[11].Value != null)
                        { GPump1Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 2, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                    if (k == 3)
                    {
                        if (Pump_dataGridView.Rows[3].Cells[9].Value != null)
                        { GPump2Valve = Pump_dataGridView.Rows[1].Cells[9].Value.ToString(); }
                        else { MessageBox.Show("펌프 밸브를 선택하세요."); }
                        if (Pump_dataGridView.Rows[3].Cells[10].Value != null)
                        { GPump2Control = Pump_dataGridView.Rows[1].Cells[10].Value.ToString(); }
                        else { MessageBox.Show("펌프 제어를 선택하세요."); }
                        if (Pump_dataGridView.Rows[3].Cells[11].Value != null)
                        { GPump2Num = Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 3, 11, 0); }
                        else { MessageBox.Show("펌프 대수를 선택하세요."); }
                    }
                }
            }
        }
       #endregion

        #region 공급
        /////////////////////////////////////////////////////공급////////////////////////////////////////////////////////////////////
        private void ce1Type_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ce1Type_comboBox.SelectedItem != null)
            {
                ce1Type = ce1Type_comboBox.SelectedItem.ToString();
                ce_Image(ce1Type, "신규");

                if (ce1Type != "전기독립형" && ce1Type != "대공간형")
                {
                    roomauto1_label.Visible = true;
                    roomauto1_ComboBox.Visible = true;
                    roomauto1_ComboBox.Items.Clear();
                    string[][] Value = Program.DB.getValue(DB.type.BaseDB_Heating, "공급설비온도차", "제어유형", "구분 = '" + ce1Type + "' And 온도차 = 'Dtheta_roomaut'");
                    if (Value.Length > 0)
                    {
                        for (int i = 0; i < Value.Length; i++)
                        {
                            roomauto1_ComboBox.Items.Add(Value[i][0]);
                        }
                    }
                }
                else
                {
                    roomauto1_label.Visible = false;
                    roomauto1_ComboBox.Visible = false;
                }
            }
            else
            {
                ce1Type = null;
                roomauto1_label.Visible = false;
                roomauto1_ComboBox.Visible = false;
            }
        }
        private void ce2Type_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ce2Type_comboBox.SelectedItem != null)
            {
                ce2Type = ce2Type_comboBox.SelectedItem.ToString();
                ce_Image(ce2Type, "신규");

                if (ce2Type != "전기독립형" && ce2Type != "대공간형")
                {
                    roomauto2_label.Visible = true;
                    roomauto2_ComboBox.Visible = true;
                    roomauto2_ComboBox.Items.Clear();
                    string[][] Value = Program.DB.getValue(DB.type.BaseDB_Heating, "공급설비온도차", "제어유형", "구분 = '" + ce2Type + "' And 온도차 = 'Dtheta_roomaut'");
                    if (Value.Length > 0)
                    {
                        for (int i = 0; i < Value.Length; i++)
                        {
                            roomauto2_ComboBox.Items.Add(Value[i][0]);
                        }
                    }
                }
                else
                {
                    roomauto2_label.Visible = false;
                    roomauto2_ComboBox.Visible = false;
                }
            }
            else
            {
                ce2Type = null;
                roomauto2_label.Visible = false;
                roomauto2_ComboBox.Visible = false;
            }
        }
        private void roomauto1_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            roomauto1 = roomauto1_ComboBox.Text;
        }
        private void roomauto2_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            roomauto2 = roomauto2_ComboBox.Text;
        }
        private void hydr1_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            hydr1 = hydr1_ComboBox.Text;
        }
        private void hydr2_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            hydr2 = hydr2_ComboBox.Text;
        }
        private void Create_ce_Table()
        {
            DataGridViewCheckBoxColumn ce_checkBoxColumn = new DataGridViewCheckBoxColumn();
            new StackedHeaderDecorator(ce_dataGridView, DataGridViewAutoSizeColumnsMode.Fill, ce_datagridviewDesign);
            ce_checkBoxColumn.HeaderText = "선택";
            ce_checkBoxColumn.Name = "check";
            ce_dataGridView.Columns.Add(ce_checkBoxColumn);
            ce_dataGridView.Columns.Add("A1", "번호");
            ce_dataGridView.Columns.Add("A2", "유형");
            ce_dataGridView.Columns.Add("A3", "구분");
            ce_dataGridView.Columns.Add("A4", "종류");
            ce_dataGridView.Columns.Add("A5", "일람표 명칭");
            ce_dataGridView.Columns.Add("A6", "용량.[kW]");
            ce_dataGridView.Columns.Add("A7", "소비전력.[kW]");
            ce_dataGridView.Columns.Add("A8", "적용 존.존번호");
            ce_dataGridView.Columns.Add("A9", "적용 존.추가입력");
            ce_dataGridView.Columns.Add("A10", "하루 중\r\n가동시간");
            ce_dataGridView.Columns[0].Width = 30;
            ce_dataGridView.Columns[1].Width = 70;
            ce_dataGridView.Columns[3].Width = 100;
            ce_dataGridView.Columns[5].Width = 100;
            ce_dataGridView.Columns[6].Width = 70;
            ce_dataGridView.Columns[7].Width = 70;
            ce_dataGridView.Columns[10].Width = 80;

        }
        private void ce1Zone_button_Click(object sender, EventArgs e)
        {
            if (ce_dataGridView.Columns.Count == 0)
            {
                Create_ce_Table();
            }
            //공조형인경우와 그외경우로 구분함
            if (ce1Type == "공조형")
            {
                Heating_ceZone ceZone = new Heating_ceZone(Num, SelectAHU_nonsplit, ce1Type); //공조기의 경우
                DialogResult result = ceZone.ShowDialog();
                if (result == DialogResult.OK)
                {
                    Load_ce(ce1Type);
                    Load_ce1Zone(ce1Type);
                }
            }
            else //그외 경우
            {
                Heating_ceZone ceZone = new Heating_ceZone(Num, SelectZone_nonsplit, ce1Type); //실내난방의 경우
                DialogResult result = ceZone.ShowDialog();
                if (result == DialogResult.OK)
                {
                    Load_ce(ce1Type);
                    Load_ce1Zone(ce1Type);
                }
            }
        }
        private void Load_ce1Zone(String ce1Type)
        {
            String[][] Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Heating_ce_Form", "존번호", "난방시스템 = '" + Num + "' And 구분 = '" + ce1Type + "'");
            if (Value.Length > 0)
            {
                if (Value.Length == 1)
                {
                    ce1Zone_textBox.Text = Value[0][0];
                }
                else
                {
                    ce1Zone_textBox.Text = Value[0][0] + "외 " + (Value.Length - 1) + "개 존";
                }
            }
        }
        private void ce2Zone_button_Click(object sender, EventArgs e)
        {
            if (ce_dataGridView.Columns.Count == 0)
            {
                Create_ce_Table();
            }
            //공조형인경우와 그외경우로 구분함
            if (ce2Type == "공조형")
            {
                Heating_ceZone ceZone = new Heating_ceZone(Num, SelectAHU_nonsplit, ce2Type); //공조기의 경우
                DialogResult result = ceZone.ShowDialog();
                if (result == DialogResult.OK)
                {
                    Load_ce(ce2Type);
                    Load_ce2Zone(ce2Type);
                }
            }
            else //그외 경우
            {
                Heating_ceZone ceZone = new Heating_ceZone(Num, SelectZone_nonsplit, ce2Type); //실내난방의 경우
                DialogResult result = ceZone.ShowDialog();
                if (result == DialogResult.OK)
                {
                    Load_ce(ce2Type);
                    Load_ce2Zone(ce2Type);
                }
            }
        }
        private void Load_ce2Zone(String ce2Type)
        {
            String[][] Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Heating_ce_Form", "존번호", "난방시스템 = '" + Num + "' And 구분 = '" + ce2Type + "'");
            if (Value.Length > 0)
            {
                if (Value.Length == 1)
                {
                    ce2Zone_textBox.Text = Value[0][0];
                }
                else
                {
                    ce2Zone_textBox.Text = Value[0][0] + "외 " + (Value.Length - 1) + "개 존";
                }
            }
        }
        private void ce_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                ce_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
                ce_SelectRow = e.RowIndex;
            }
        }
        private void ce_Remove_button_Click(object sender, EventArgs e)
        {
            for (int i = ce_dataGridView.Rows.Count - 1; i >= 0; i--)
            {
                if (Convert.ToBoolean(ce_dataGridView.Rows[i].Cells[0].Value))
                {
                    String _번호 = ce_dataGridView.Rows[i].Cells[1].Value.ToString();
                    String _존번호 = ce_dataGridView.Rows[i].Cells[8].Value.ToString();
                    Program.DB.deleteValue(DB.type.ProjDB, "Heating_ce_Form", "존번호 ='" + _존번호 + "' AND 번호 = '" + _번호 + "' AND 난방시스템 = '" + Num + "'");
                    ce_dataGridView.Rows.Remove(ce_dataGridView.Rows[i]);
                }
            }
        }
        private void Load_ce(string CE)
        {
            String[][] Value = Program.DB.getValue(DB.type.ProjDB, "Heating_ce_Form", "번호,유형,구분,종류,존번호,추가유형,가동시간", "난방시스템 = '" + Num + "' And 구분 = '" + CE + "'");

            int Sum = 1;
            if (Value.Length > 0)
            {
                for (int n = 0; n < Value.Length; n++)
                {
                    int nRow = ce_dataGridView.Rows.Add();
                    DataGridViewComboBoxCell 추가입력comboBox = new DataGridViewComboBoxCell();
                    if (CE == "방열기형")
                    {
                        추가입력comboBox.Items.AddRange(new string[] { "내벽", "유리", "외벽" });
                        ce_dataGridView.Rows[nRow].Cells[9] = 추가입력comboBox;
                    }
                    else if (CE == "구조체일체형")
                    {
                        추가입력comboBox.Items.AddRange(new string[] { "구조체매립형", "그외" });
                        ce_dataGridView.Rows[nRow].Cells[9] = 추가입력comboBox;
                    }
                    else if (Value[n][3].ToString() == "공조기(일반)")
                    {
                        추가입력comboBox.Items.AddRange(new string[] { "벽수평공급형", "천장공급형" });
                        ce_dataGridView.Rows[nRow].Cells[9] = 추가입력comboBox;
                    }
                    else if (Value[n][3].ToString() == "바닥")
                    {
                        추가입력comboBox.Items.AddRange(new string[] { "배관하부단열없음", "배관하부단열있음", "바닥열관류율 0.35이하" });
                        ce_dataGridView.Rows[nRow].Cells[9] = 추가입력comboBox;
                    }
                    else
                    {
                        추가입력comboBox.Items.AddRange(new string[] { "해당없음" });
                        ce_dataGridView.Rows[nRow].Cells[9] = 추가입력comboBox;
                        ce_dataGridView.Rows[nRow].Cells[9].Value = "해당없음";
                    }

                    ce_dataGridView.Rows[nRow].Cells[1].Value = Value[n][0];//번호
                    ce_dataGridView.Rows[nRow].Cells[2].Value = Value[n][1];//유형
                    ce_dataGridView.Rows[nRow].Cells[3].Value = Value[n][2];//구분
                    ce_dataGridView.Rows[nRow].Cells[4].Value = Value[n][3];//종류

                    string[][] 존정보 = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호", "존번호 = '" + Value[n][4] + "'");
                    if (존정보.Length > 0)
                    {
                        ce_dataGridView.Rows[nRow].Cells[8].Value = 존정보[0][0];
                    }
                    ce_dataGridView.Rows[nRow].Cells[9].Value = Value[n][5];//추가유형
                    ce_dataGridView.Rows[nRow].Cells[10].Value = Value[n][6];//가동시간

                    string substring = Value[n][0].ToString().Split('_')[0];
                    string[][] 일람표정보 = Program.DB.getValue(DB.type.ProjDB, "User_ce", "명칭,용량_난방,소비전력_난방", "번호 = '" + substring + "'");
                    if (일람표정보.Length > 0)
                    {
                        ce_dataGridView.Rows[nRow].Cells[5].Value = 일람표정보[0][0]; //명칭
                        ce_dataGridView.Rows[nRow].Cells[6].Value = 일람표정보[0][1]; //용량
                        ce_dataGridView.Rows[nRow].Cells[7].Value = 일람표정보[0][2]; //소비전력
                    }

                    String[][] Value2 = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "냉난방시간", "존번호='" + Value[n][4] + "'");
                    DataGridViewComboBoxCell 가동시간comboBox = new DataGridViewComboBoxCell();
                    if (Value2.Length > 0)
                    {
                        for (int h = 0; h < Convert.ToInt16(Value2[0][0]) + 1; h++)
                        {
                            가동시간comboBox.Items.Add(h.ToString());
                        }

                        ce_dataGridView.Rows[nRow].Cells[10] = 가동시간comboBox;
                        if (Value[n][6] == null || Value[n][6] == "")
                        { ce_dataGridView.Rows[nRow].Cells[10].Value = Value2[0][0]; }
                        else
                        {
                            ce_dataGridView.Rows[nRow].Cells[10].Value = Value[n][6];
                        }
                    }
                }
            }
            else
            {
                ce1Type_comboBox.Items.Clear();
                ce2Type_comboBox.Items.Clear();
                string[] ceType = Load_UserCE();
                for (int i = 0; i < ceType.GetLength(0); i++) //구분으로 대류형, 방열기형, 구조체일체형...
                {
                    ce1Type_comboBox.Items.Add(ceType[i]);
                    ce2Type_comboBox.Items.Add(ceType[i]);
                }
            }

        }
        private Boolean ce_datagridviewDesign(DataGridViewCell cell, int column, int row) //?
        {
            if (ce_dataGridView.Rows[row].Cells[1].Value != null)
            {
                if (column == 6 || column == 7)
                {
                    cell.Style.BackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.ForeColor = Color.Black;
                    cell.Style.SelectionBackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.SelectionForeColor = Color.Black;
                    return true;
                }
                else { return false; }
            }
            else return false;
        }
        private void Save_ce()
        {
            Program.DB.deleteValue(DB.type.ProjDB, "Heating_ce_Form", "난방시스템 = '" + Num + "'");
            if (ce_dataGridView.Rows.Count == 0)
            {
                MessageBox.Show("공급설비를 입력하세요.");
                return;
            }
            for (int n = 0; n < ce_dataGridView.Rows.Count; n++)
            {
                String 존번호, 공급설비번호;
                int index = ce_dataGridView.Rows[n].Cells[1].Value.ToString().IndexOf("CE");
                존번호 = ce_dataGridView.Rows[n].Cells[8].Value.ToString();
                공급설비번호 = ce_dataGridView.Rows[n].Cells[1].Value.ToString();
                Program.DB.setValue(DB.type.ProjDB, "Heating_ce_Form", "존번호,프로젝트유형,난방시스템,유형,구분,종류,번호,추가유형,가동시간"
                , "'" + 존번호 + "','" + 프로젝트유형[0][0] + "','" + Num + "','" + ce_dataGridView.Rows[n].Cells[2].Value + "','" + ce_dataGridView.Rows[n].Cells[3].Value + "','" + ce_dataGridView.Rows[n].Cells[4].Value + "','" + 공급설비번호 + "','" + ce_dataGridView.Rows[n].Cells[9].Value + "','" + ce_dataGridView.Rows[n].Cells[10].Value + "'", "");
            }
        }
        #endregion

        #region 이미지
        ///////////////////////////////////////그림 넣기///////////////////////////////////////////////////////////

        //분배설비넣기
        //메인설비 + 메인열원설비
        //서브설비 + 서브열원설비
        //저장설비
        //펌프
        //공급설비



        private void LoadImage() // 1.분배설비 그림넣기
        {
            string[][] Image = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형 = '분배설비'");
            if (Image.Length > 0)
            {
                DistpictureBox.Location = new Point(0, 0);
                DistpictureBox.Size = new System.Drawing.Size(900, 290);
                DistpictureBox.Load(Program.gPath + Image[0][0]);
                DistpictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
        }

        private void MainSystemImage(string type, string install)//2.메인설비 그림
        {
            string[][] image1 = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지",
                "설비유형='" + type + "' And 설치유형='" + install + "' And 항목유형 ='생산설비'");
            if (image1.Length > 0)
            {
                SyspictureBox.Visible = true;
                SyspictureBox.Location = new Point(350, 77);
                SyspictureBox.Size = new System.Drawing.Size(110, 170);
                SyspictureBox.Load(Program.gPath + image1[0][0]);
                SyspictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SyspictureBox.Visible = false;
            }
        }
        private void HeatSourceImage(string HeatSource, string Install_f)  // 3. 열원 이미지
        {
            string[][] image = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형 = '열원' AND 설비유형='" + HeatSource + "' And 설치유형='" + Install_f + "'");
            if (image.Length > 0)
            {
                SourcepictureBox.Visible = true;
                SourcepictureBox.Location = new Point(245, 87);
                SourcepictureBox.Size = new System.Drawing.Size(110, 160);
                SourcepictureBox.Load(Program.gPath + image[0][0]);
                SourcepictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SourcepictureBox.Visible = false;
            }
        }


        void SubDist()
        {
            string[][] image1 = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지",
              "설비유형='서브' And 항목유형 ='분배설비'");
            if (image1.Length > 0)
            {
                SubDistpictureBox.Visible = true;
                SubDistpictureBox.Location = new Point(0, 0);
                SubDistpictureBox.Size = new System.Drawing.Size(235, 290);
                SubDistpictureBox.Load(Program.gPath + image1[0][0]);
                SubDistpictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SubDistpictureBox.Visible = false;
            }
            string[][] image2 = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지",
             "설비유형='서브2' And 항목유형 ='분배설비'");
            if (image2.Length > 0)
            {
                SubDist2pictureBox.Visible = true;
                SubDist2pictureBox.Visible = true;
                SubDist2pictureBox.Location = new Point(620, 157);
                SubDist2pictureBox.Size = new System.Drawing.Size(53, 65);
                SubDist2pictureBox.Load(Program.gPath + image2[0][0]);
                SubDist2pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SubDist2pictureBox.Visible = false;
            }
        }
        void SubSystemImage(string type, string install) //서브설비 이미지
        {
            string[][] image1 = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지",
               "설비유형='" + type + "' And 설치유형='" + install + "' And 항목유형 ='생산설비'");
            if (image1.Length > 0)
            {
                SubsyspictureBox.Visible = true;
                SubsyspictureBox.Location = new Point(100, 77);
                SubsyspictureBox.Size = new System.Drawing.Size(110, 170);
                SubsyspictureBox.Load(Program.gPath + image1[0][0]);
                SubsyspictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SubsyspictureBox.Visible = false;
            }
        }
        void SubSourceImage(string type, string install) //서브설비열원 이미지
        {
            string[][] image1 = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지",
               "설비유형='" + type + "' And 설치유형='" + install + "' And 항목유형 ='열원'");
            if (image1.Length > 0)
            {
                SubsourcepictureBox.Visible = true;
                SubsourcepictureBox.Location = new Point(-5, 87);
                SubsourcepictureBox.Size = new System.Drawing.Size(110, 160);
                SubsourcepictureBox.Load(Program.gPath + image1[0][0]);
                SubsourcepictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                SubsourcepictureBox.Visible = false;
            }
        }

        private void StorageImage(string install)//３.저장설비 그림
        {
            if (StorageUse == "축열탱크 없음")
            {
                StopictureBox.Visible = false;
            }
            else
            {
                string[][] stoimage = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형='저장설비' And 설치유형='" + install + "'");
                if (stoimage.Length > 0)
                {
                    StopictureBox.Visible = true;
                    StopictureBox.Location = new Point(490, 80);
                    StopictureBox.Size = new System.Drawing.Size(125, 170);
                    StopictureBox.Load(Program.gPath + stoimage[0][0]);
                    StopictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                }
            }
        }

        void Stopump() //저장설비 펌프
        {
            if (StoragePumpUse == "축열펌프 있음")
            {
                string[][] stoimage = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형='분배설비' And 설비유형='펌프'");
                stopumppictureBox.Visible = true;
                stopumppictureBox.Location = new Point(470, 148);
                stopumppictureBox.Size = new System.Drawing.Size(22, 38);
                stopumppictureBox.Load(Program.gPath + stoimage[0][0]);
                stopumppictureBox.SizeMode = PictureBoxSizeMode.Zoom;

            }
            else
            {
                stopumppictureBox.Visible = false;
            }

        }

        void Dispump() //분배설비 펌프
        {
            if (PumpUse == "펌프 있음")
            {
                string[][] stoimage = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형='분배설비' And 설비유형='펌프'");
                pumppictureBox.Visible = true;
                pumppictureBox.Location = new Point(685, 148);
                pumppictureBox.Size = new System.Drawing.Size(22, 38);
                pumppictureBox.Load(Program.gPath + stoimage[0][0]);
                pumppictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                pumppictureBox.Visible = false;
            }

        }

        private void ce_Image(string _type, string _Install) //공급설비 그림 넣기
        {
            string[][] image;
            if (_type == "CAV유닛" || _type == "VAV유닛" || _type == "파워팬유닛")
            {
                image = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형= '공급설비' And 설비유형='공조기' And 설치유형 = '" + _Install + "'");
            }
            else
            {
                image = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", "항목유형= '공급설비' And 설비유형='" + _type + "' And 설치유형 = '" + _Install + "'");
            }
            if (image.Length > 0)
            {
                if (_type == ce1Type)
                {
                    ce1_pictureBox.Visible = true;
                    ce1_pictureBox.Location = new Point(711, 38);
                    ce1_pictureBox.Size = new System.Drawing.Size(182, 80);
                    ce1_pictureBox.Load(Program.gPath + image[0][0]);
                    ce1_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                }
                else if (_type == ce2Type)
                {
                    ce2_pictureBox.Visible = true;
                    ce2_pictureBox.Location = new Point(711, 118);
                    ce2_pictureBox.Size = new System.Drawing.Size(182, 80);
                    ce2_pictureBox.Load(Program.gPath + image[0][0]);
                    ce2_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                }
                else
                {
                    ce1Type = "CAV유닛";
                    ce1_pictureBox.Visible = true;
                    ce1_pictureBox.Size = new System.Drawing.Size(260, 60);
                    ce1_pictureBox.Location = new Point(250, 10);
                    ce1_pictureBox.Load(Program.gPath + image[0][0]);
                    ce1_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                    ce1_pictureBox.BackColor = Color.Transparent;
                    ce1_pictureBox.Parent = DistpictureBox;

                }
            }

        }


        #endregion

        #region 세이브

        private void Save_Image()
        {
            try
            {
                Bitmap bmp = new Bitmap(ImagePanel.Width, ImagePanel.Height);
                ImagePanel.DrawToBitmap(bmp, new Rectangle(0, 0, ImagePanel.Width, ImagePanel.Height));

                string pid = "0000-00-00";
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트번호");
                if (Value.Length > 0)
                {
                    pid = Value[0][0];
                }

                Directory.CreateDirectory(Program.gPath + "\\projects\\" + pid);

                string ImageName = "/projects/" + pid + "/" + Num + ".png";
                string imagePath = Program.gPath + ImageName;

                bmp.Save(imagePath, System.Drawing.Imaging.ImageFormat.Png);
            }
            catch (Exception ex)
            {
                MessageBox.Show("오류 발생: " + ex.Message);
            }
        }
        public bool ValidateAndSave(bool isManualSave = false)
        {
            try
            {
                if (Name == null)
                {
                    DialogResult res = MessageBox.Show("저장하시겠습니까?", "저장", MessageBoxButtons.YesNo);
                    if (res == DialogResult.Yes)
                    {
                        MessageBox.Show("난방시스템 명칭을 입력하세요.");
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
                else
                {
                    Save_Image();
                    Save(isManualSave);
                    if (SelectSolar_split.Count > 0)
                    {
                        SaveSolar(isManualSave); //새로 추가함
                    }
                    if (SelectFC_split.Count > 0)
                    {
                        SaveFC(isManualSave); //새로 추가함
                    }
                    return true;
                }
                return true;
            }
            catch (Exception ex)
            {
                // 디버깅 중단점 방지를 위해 예외를 무시하거나 로그만 남김
                System.Diagnostics.Debug.WriteLine($"ValidateAndSave 오류: {ex.Message}");
                return false;
            }
        }
        private void Cal_PumpHead()
        {
            double floorLoss = ce1Type == "구조체일체형" || ce2Type == "구조체일체형" ? 4.5 : 0;
            double radiatorLoss = ce1Type == "방열기형" || ce2Type == "방열기형" ? 2 : 0;
            Pump1Head = 0.13 * MaxPipeLength + floorLoss + 1 + 10 + radiatorLoss;
        }

        private void Save(bool isManualSave = false)
        {
            if (PumpUse != "펌프 있음" && MaxPipeLength > 0)
            {
                Cal_PumpHead();
            }
            remove_gen();
            BoilerNum_nonsplit = "";
            SolarNum_nonsplit = ""; SolarDirection_nonsplit = ""; SolarDegree_nonsplit = "";
            ASNum_nonsplit = "";
            HPNum_nonsplit[0] = ""; HPNum_nonsplit[1] = ""; HPNum_nonsplit[2] = "";
            HPSupply_nonsplit[0] = ""; HPSupply_nonsplit[1] = ""; HPSupply_nonsplit[2] = "";
            HPControl_nonsplit[0] = ""; HPControl_nonsplit[1] = ""; HPControl_nonsplit[2] = ""; //외기/지열/지하수 순 
            NonSplit_BoilerNum();
            NonSplit_Solar();
            NonSplit_FC();
            NonSplit_HP();
            NonSplit_AS();
            Save_Pump();
            Save_ce();
            Pipe_Save();
            SPipe_Save();




            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,명칭,존,공조기", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + Name + "','" + SelectZone_nonsplit + "','" + SelectAHU_nonsplit + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,설치위치,공급환수온도,복합설비유무,주요설비,보조설비1,보조설비2", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SystemLoacation + "','" + SLRL + "','" + Complex + "','" + MainSystem + "','" + Sub1System + "','" + Sub2System + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,보일러종류,보일러대수", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectBoiler_nonsplit + "','" + BoilerNum_nonsplit + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,태양열번호,모듈개수,모듈방위,모듈기울기", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectSolar_nonsplit + "','" + SolarNum_nonsplit + "','" + SolarDirection_nonsplit + "','" + SolarDegree_nonsplit + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,외기히트펌프번호,외기히트펌프공급방식,외기히트펌프제어방식,외기히트펌프대수", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectHP_nonsplit[0] + "','" + HPSupply_nonsplit[0] + "','" + HPControl_nonsplit[0] + "','" + HPNum_nonsplit[0] + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,지열히트펌프번호,지열히트펌프공급방식,지열히트펌프제어방식,지열히트펌프대수", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectHP_nonsplit[1] + "','" + HPSupply_nonsplit[1] + "','" + HPControl_nonsplit[1] + "','" + HPNum_nonsplit[1] + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,지하수히트펌프번호,지하수히트펌프공급방식,지하수히트펌프제어방식,지하수히트펌프대수", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectHP_nonsplit[2] + "','" + HPSupply_nonsplit[2] + "','" + HPControl_nonsplit[2] + "','" + HPNum_nonsplit[2] + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,흡수식온수기번호,흡수식온수기대수", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectAS_nonsplit + "','" + ASNum_nonsplit + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,지역난방번호", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectDH_nonsplit + "'", "번호");

            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,공급설비1종류,공급설비2종류,생산설비1제어,생산설비2제어,유량밸런스1,유량밸런스2", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + ce1Type + "','" + ce2Type + "','" + roomauto1 + "','" + roomauto2 + "','" + hydr1 + "','" + hydr2 + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,축열유무,축열펌프유무,축열펌프,축열용량", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + StorageUseInstall + "','" + StoragePumpUse + "','" + StoragePump + "','" + Vs.ToString() + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,공급온도,환수온도", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + theta_flw.ToString() + "','" + theta_ret.ToString() + "'", "번호");
            Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,연료전지번호,연료전지대수,연료전지설치유형,연료전지생산유형", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + SelectFC_nonsplit + "','" + FCNum_nonsplit + "','" + FCElecInstall_nonsplit + "','" + FCElecHeat_nonsplit + "'", "번호");

            if ((MainSystem == "지열 히트펌프" || MainSystem == "지하수 히트펌프") || (Sub1System == "지열 히트펌프" || Sub1System == "지하수 히트펌프") || (Sub2System == "지열 히트펌프" || Sub2System == "지하수 히트펌프"))
            {
                Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,펌프유무,펌프방식,펌프1종류,펌프2종류,펌프1밸브,펌프2밸브,펌프1제어,펌프2제어,펌프1대수,펌프2대수,펌프1유량,펌프2유량,펌프1양정,펌프2양정", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + PumpUse + "','" + (PumpMethod + "+" + GPumpMethod) + "','" + (Pump1 + "+" + GPump1) + "','" + (Pump2 + "+" + GPump2) + "','" + (Pump1Valve + "+" + GPump1Valve) + "','" + (Pump2Valve + "+" + GPump2Valve) + "','" + (Pump1Control + "+" + GPump1Control) + "','" + (Pump2Control + "+" + GPump2Control) + "','" + (Pump1Num.ToString() + "+" + GPump1Num.ToString()) + "','" + (Pump2Num.ToString() + "+" + GPump2Num.ToString()) + "','" + (Pump1Volume.ToString() + "+" + GPump1Volume.ToString()) + "','" + (Pump2Volume.ToString() + "+" + GPump2Volume.ToString()) + "','" + (Pump1Head.ToString() + "+" + GPump1Head.ToString()) + "','" + (Pump2Head.ToString() + "+" + GPump2Head.ToString()) + "'", "번호");
            }
            else
            {
                Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,프로젝트유형,펌프유무,펌프방식,펌프1종류,펌프2종류,펌프1밸브,펌프2밸브,펌프1제어,펌프2제어,펌프1대수,펌프2대수,펌프1유량,펌프2유량,펌프1양정,펌프2양정,내장펌프최대배관길이", "'" + Num_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + PumpUse + "','" + PumpMethod + "','" + Pump1 + "','" + Pump2 + "','" + Pump1Valve + "','" + Pump2Valve + "','" + Pump1Control + "','" + Pump2Control + "','" + Pump1Num.ToString() + "','" + Pump2Num.ToString() + "','" + Pump1Volume.ToString() + "','" + Pump2Volume.ToString() + "','" + Pump1Head.ToString() + "','" + Pump2Head.ToString() + "','" + MaxPipeLength.ToString() + "'", "번호");
            }

        }

        public void SaveFC(bool isManualSave = false)
        {
            //SelectFC_nonsplit, FCNum_nonsplit, FCElecInstall_nonsplit, FCElecHeat_nonsplit
            string 적용유형;
            string 적용설비 = "난방";
            if (MainSystem_comboBox.Text == "연료전지") 적용유형 = "주요설비";
            else if (Sub1System_comboBox.Text == "연료전지") 적용유형 = "보조설비1";
            else if (Sub2System_comboBox.Text == "연료전지") 적용유형 = "보조설비2";
            else 적용유형 = null;
            if (적용유형 != null)
            {
                string fcenum = FC_num();

                if (FCNum_nonsplit != null && FCNum_nonsplit != "")
                {
                    Program.DB.setValue(DB.type.ProjDB, "FC_Form", "번호,프로젝트유형,연료전지번호,설비번호,적용설비,적용유형,연료전지대수,연료전지설치유형,연료전지생산유형",
                    "'" + fcenum + "','" + 프로젝트유형[0][0] + "','" + SelectFC_nonsplit + "','" + Num_textBox.Text + "','" + 적용설비 + "','" + 적용유형 + "','" + FCNum_nonsplit +
                    "','" + FCElecInstall_nonsplit + "', '" + FCElecHeat_nonsplit + "'", "번호,연료전지번호,설비번호");
                }

            }


        } //새로추가함

        public string FC_num()
        {
            string[][] check = Program.DB.getValue(DB.type.ProjDB, "FC_Form", "번호,연료전지번호,설비번호", "연료전지번호 = '" + SelectFC_nonsplit + "' and  설비번호= '" + Num_textBox.Text + "'");
            string fcenum = null;
            if (check.Length > 0)
            {
                if (check[0][0] != null && check[0][0] != "")
                {
                    fcenum = check[0][0];
                }
                else
                {
                    fcenum = Program.UTIL.CreateNum("FC_Form", "번호", "FCE");
                }
            }
            else
            {
                fcenum = Program.UTIL.CreateNum("FC_Form", "번호", "FCE");
            }
            return fcenum;
        } //새로추가함

        public void SaveSolar(bool isManualSave = false)
        {
            string 적용유형;
            string 적용설비 = "난방";
            if (MainSystem_comboBox.Text == "태양열시스템") 적용유형 = "주요설비";
            else if (Sub1System_comboBox.Text == "태양열시스템") 적용유형 = "보조설비1";
            else if (Sub2System_comboBox.Text == "태양열시스템") 적용유형 = "보조설비2";
            else 적용유형 = null;

            if (적용유형 != null)
            {
                string stnum = solar_num();

                Program.DB.setValue(DB.type.ProjDB, "SolarTherm_Form", "번호,프로젝트유형,태양열번호,설비번호,적용설비,적용유형,모듈개수,방위,기울기",
                     "'" + stnum + "','" + 프로젝트유형[0][0] + "','" + SelectSolar_nonsplit + "','" + Num_textBox.Text + "','" + 적용설비 + "','" + 적용유형 + "','" + SolarNum_nonsplit +
                     "','" + SolarDirection_nonsplit + "', '" + SolarDegree_nonsplit + "'", "번호,태양열번호,설비번호");
            }


        } //새로추가함

        public string solar_num()
        {
            string[][] check = Program.DB.getValue(DB.type.ProjDB, "SolarTherm_Form", "번호,태양열번호,설비번호", "태양열번호 = '" + SelectSolar_nonsplit + "' and  설비번호= '" + Num_textBox.Text + "'");
            string stnum = null;
            if (check.Length > 0)
            {
                if (check[0][0] != null && check[0][0] != "")
                {
                    stnum = check[0][0];
                }
                else
                {
                    stnum = Program.UTIL.CreateNum("SolarTherm_Form", "번호", "ST");
                }
            }
            else
            {
                stnum = Program.UTIL.CreateNum("SolarTherm_Form", "번호", "ST");
            }
            return stnum;
        } //새로추가함

        private void remove_gen()
        {//보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템", "연료전지

            if (Complex == "단일설비가동")
            {
                Sub1System = null;
            }
            if (MainSystem != "보일러" && Sub1System != "보일러")
            {
                SelectBoiler_nonsplit = null; BoilerNum_nonsplit = null;
                Boiler_dataGridView.Rows.Clear();
            }
            if ((MainSystem != "외기 히트펌프" && Sub1System != "외기 히트펌프") && (MainSystem != "태양열 융합 히트펌프" && Sub1System != "태양열 융합 히트펌프"))
            {
                SelectHP_nonsplit[0] = null;
                HPNum_nonsplit[0] = null;
                HPSupply_nonsplit[0] = null;
                HPControl_nonsplit[0] = null;

            }
            if (MainSystem != "지열 히트펌프" && Sub1System != "지열 히트펌프")
            {
                SelectHP_nonsplit[1] = null;
                HPNum_nonsplit[1] = null;
                HPSupply_nonsplit[1] = null;
                HPControl_nonsplit[1] = null;
            }

            if (MainSystem != "지하수 히트펌프" && Sub1System != "지하수 히트펌프")
            {
                SelectHP_nonsplit[2] = null;
                HPNum_nonsplit[2] = null;
                HPSupply_nonsplit[2] = null;
                HPControl_nonsplit[2] = null;
            }

            if (MainSystem != "흡수식온수기" && Sub1System != "흡수식온수기")
            {
                SelectAS_nonsplit = null;
                ASNum_nonsplit = null;
                AS_dataGridView.Rows.Clear();
            }

            if (MainSystem != "지역난방" && Sub1System != "지역난방")
            {
                SelectDH_nonsplit = null;
                DH_dataGridView.Rows.Clear();
            }

            if (MainSystem != "태양열시스템" && Sub1System != "태양열시스템")
            {
                SelectSolar_nonsplit = null;
                SolarNum_nonsplit = null;
                SolarDirection_nonsplit = null;
                SolarDegree_nonsplit = null;
                Solar_dataGridView.Rows.Clear();
            }

            if (MainSystem != "연료전지" && Sub1System != "연료전지")
            {
                SelectFC_nonsplit = null;
                FCNum_nonsplit = null;
                FCElecInstall_nonsplit = null;
                FCElecHeat_nonsplit = null;
                FC_dataGridView.Rows.Clear();
            }

            if (SelectHP_nonsplit[0] == null && SelectHP_nonsplit[1] == null && SelectHP_nonsplit[2] == null)
            {
                HP_dataGridView.Rows.Clear();
            }
        }
        public static bool OnLoadListProc(Form form)
        {
            List_HeatingSystem f = (List_HeatingSystem)form;
            f.load_List();
            return true;
        }

        private void reset()
        {
            Num = null; Name = null; SelectZone_nonsplit = null; SelectAHU_nonsplit = null;
            SystemLoacation = null; SLRL = null; Complex = null; MainSystem = null; Sub1System = null; Sub2System = null;
            SelectBoiler_nonsplit = null; BoilerNum_nonsplit = null;
            SelectSolar_nonsplit = null; SolarNum_nonsplit = null; SolarDirection_nonsplit = null; SolarDegree_nonsplit = null; SelectFC_nonsplit = null; FCNum_nonsplit = null; FCElecInstall_nonsplit = null; FCElecHeat_nonsplit = null;
            SelectAS_nonsplit = null; ASNum_nonsplit = null; SelectDH_nonsplit = null;
            SelectHP_nonsplit[0] = null; SelectHP_nonsplit[1] = null; SelectHP_nonsplit[2] = null;
            HPNum_nonsplit[0] = null; HPNum_nonsplit[1] = null; HPNum_nonsplit[2] = null;
            HPSupply_nonsplit[0] = null; HPSupply_nonsplit[1] = null; HPSupply_nonsplit[2] = null;
            HPControl_nonsplit[0] = null; HPControl_nonsplit[1] = null; HPControl_nonsplit[2] = null;
            PumpUse = null; PumpMethod = null; Pump1 = null; Pump2 = null; Pump1Valve = null; Pump2Valve = null; Pump1Control = null; Pump2Control = null; Pump1Num = 0; Pump2Num = 0;
            GPump1 = null; GPump2 = null; GPump1Valve = null; GPump2Valve = null; GPump1Control = null; GPump2Control = null; GPump1Num = 0; GPump2Num = 0;
            MaxPipeLength = 0;
            Pump1Head = 0; Pump2Head = 0; Pump1Volume = 0; Pump2Volume = 0; GPump1Head = 0; GPump2Head = 0; GPump1Volume = 0; GPump2Volume = 0;
            ce1Type = null; ce2Type = null;
            roomauto1 = null; roomauto2 = null;
            hydr1 = null; hydr2 = null;
            StorageUse = null; StoragePumpUse = null; StoragePump = null; Vs = 0; StorageUseInstall = null; StorageInstall = null;
            ZoneArea = 0;
            AhuArea = 0;
            SelectAHU_split.Clear(); SelectZone_split.Clear(); SelectBoiler_split.Clear(); SelectAirHP_split.Clear(); SelectGroundHP_split.Clear(); SelectGWHP_split.Clear(); SelectSolar_split.Clear(); SelectAS_split.Clear(); SelectDH_split.Clear(); SelectFC_split.Clear();

            Num_textBox.Text = null;
            Name_textBox.Text = null;
            Zone_textBox.Text = null;
            AHU_textBox.Text = null;

            SystemLoacation_comboBox.SelectedItem = null;
            SLRL_comboBox.SelectedItem = null;
            Complex_comboBox.SelectedItem = null;
            MainSystem_comboBox.SelectedItem = null;
            MainUserList_textBox.Text = null;
            Sub1System_comboBox.SelectedItem = null;
            Sub1UserList_textBox.Text = null;
            Sub2System_comboBox.SelectedItem = null;
            Sub2UserList_textBox.Text = null;

            Boiler_dataGridView.Columns.Clear();
            Boiler_dataGridView.Rows.Clear();
            Boiler_dataGridView.Visible = false;

            HP_dataGridView.Columns.Clear();
            HP_dataGridView.Rows.Clear();
            HP_dataGridView.Visible = false;

            AS_dataGridView.Columns.Clear();
            AS_dataGridView.Rows.Clear();
            AS_dataGridView.Visible = false;

            Solar_dataGridView.Columns.Clear();
            Solar_dataGridView.Rows.Clear();
            Solar_dataGridView.Visible = false;

            FC_dataGridView.Columns.Clear();
            FC_dataGridView.Rows.Clear();
            FC_dataGridView.Visible = false;

            DH_dataGridView.Columns.Clear();
            DH_dataGridView.Rows.Clear();
            DH_dataGridView.Visible = false;

            PumpUse_comboBox.SelectedItem = null;
            controlComboBox.SelectedItem = null;
            PumpMethod_comboBox.SelectedItem = null;
            Pump1_textBox.Text = null;
            Pump2_textBox.Text = null;
            Pump_dataGridView.Columns.Clear();
            Pump_dataGridView.Rows.Clear();

            ce1Type_comboBox.SelectedItem = null;
            ce2Type_comboBox.SelectedItem = null;
            roomauto1_ComboBox.SelectedItem = null;
            roomauto2_ComboBox.SelectedItem = null;
            hydr1_ComboBox.SelectedItem = null;
            hydr2_ComboBox.SelectedItem = null;
            ce1Zone_textBox.Text = null;
            ce2Zone_textBox.Text = null;
            ce_dataGridView.Columns.Clear();
            ce_dataGridView.Rows.Clear();

            StorageUse_comboBox.SelectedItem = null;
            Vs_textBox.Text = null;
            StoragePump_comboBox.SelectedItem = null;
            StoragePump_textBox.Text = null;
           
            Vs_textBox.Text = null;

            ce1_pictureBox.Visible = false;
            ce2_pictureBox.Visible = false;

            Zone_Qba_textBox.Text = null;
            Zone_Qmax_textBox.Text = null;
            Zone_Area_textBox.Text = null;
            AHU_Qba_textBox.Text = null;
            AHU_Qmax_textBox.Text = null;
            AHU_Area_textBox.Text = null;

            //분배열손실항목 추가
            Pipe_dataGridView.Visible = false;
            Pipe_dataGridView.Columns.Clear();
            Pipe_dataGridView.Rows.Clear();
            PipeIns = null;
            PipeIns_Ramda_textBox.Text = null;
            PipeIns_textBox.Text = null;
            PipeD_SelectMode = null;
            //저장 탱크 분배열손실 항목 추가
            SPipe_dataGridView.Visible = false;
            SPipe_dataGridView.Columns.Clear();
            SPipe_dataGridView.Rows.Clear();
            SPipeIns = null;
            SPipeIns_Ramda_textBox.Text = null;
            SPipeIns_textBox.Text = null;
            SPipeD_SelectMode = null;
        }

        #endregion

        #region 로드
        public void LoadData(String ID)            // 리스트에서 항목 더블 클릭시 - 뷰를 ID 의 getValue 값으로 채우기
        {
            reset();

            Num_textBox.Text = ID;
            Num = ID;

            string[][] Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "명칭,존,공조기", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                Name_textBox.Text = Value[0][0];
                Name = Value[0][0];

                SelectZone_nonsplit = Value[0][1];
                Split_Zone(SelectZone_nonsplit);
                SelectAHU_nonsplit = Value[0][2];
                Split_AHU(SelectAHU_nonsplit);

            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "설치위치,공급환수온도,공급온도,환수온도,복합설비유무,주요설비,보조설비1", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SystemLoacation_comboBox.SelectedItem = Value[0][0];
                SystemLoacation = Value[0][0];

                SLRL_comboBox.SelectedItem = Value[0][1];
                SLRL = Value[0][1];
                if (SLRL != "해당없음")
                {
                    theta_flw_textBox.Text = Value[0][2].ToString();
                    theta_ret_textBox.Text = Value[0][3].ToString();
                }

                Complex_comboBox.SelectedItem = Value[0][4];
                Complex = Value[0][4];

                if (Complex != "복합설비가동")
                {
                    MainSystem = Value[0][5];
                    MainSystem_comboBox.SelectedItem = Value[0][5];
                }
                else
                {
                    MainSystem = Value[0][5];
                    MainSystem_comboBox.SelectedItem = Value[0][5];
                    Sub1System = Value[0][6];
                    Sub1System_comboBox.SelectedItem = Value[0][6];
                }

                //Sub2System = Value[0][5];
                //Sub2System_comboBox.SelectedItem = Value[0][5];
            }
            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "보일러종류,보일러대수", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SelectBoiler_nonsplit = Value[0][0];

                if (SelectBoiler_nonsplit != "" && SelectBoiler_nonsplit != null)
                {
                    HeatS_type = "수방식";
                    Split_Boiler(SelectBoiler_nonsplit);

                    BoilerNum_nonsplit = Value[0][1];
                    Split_BoilerNum(BoilerNum_nonsplit);

                }
            }
            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "연료전지번호,연료전지대수,연료전지설치유형,연료전지생산유형", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SelectFC_nonsplit = Value[0][0];

                if (SelectFC_nonsplit != "" && SelectFC_nonsplit != null)
                {
                    Split_FC(SelectFC_nonsplit);

                    FCNum_nonsplit = Value[0][1];
                    Split_FCNum(FCNum_nonsplit);



                    FCElecInstall_nonsplit = Value[0][2];
                    Split_FCElecInstall(FCElecInstall_nonsplit);

                    FCElecHeat_nonsplit = Value[0][3];
                    Split_FCElecHeat(FCElecHeat_nonsplit);
                    HeatS_type = "수방식";
                }
            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "태양열번호,모듈개수,모듈방위,모듈기울기", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SelectSolar_nonsplit = Value[0][0];

                if (SelectSolar_nonsplit != "" && SelectSolar_nonsplit != null)
                {
                    Split_Solar(SelectSolar_nonsplit);

                    SolarNum_nonsplit = Value[0][1];
                    Split_SolarNum(SolarNum_nonsplit);

                    SolarDirection_nonsplit = Value[0][2];
                    Split_SolarDirection(SolarDirection_nonsplit);

                    SolarDegree_nonsplit = Value[0][3];
                    Split_SolarDegree(SolarDegree_nonsplit);
                    HeatS_type = "수방식";
                }
            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "외기히트펌프번호,외기히트펌프공급방식,외기히트펌프제어방식,외기히트펌프대수," +
                    "지열히트펌프번호,지열히트펌프공급방식,지열히트펌프제어방식,지열히트펌프대수," +
                    "지하수히트펌프번호,지하수히트펌프공급방식,지하수히트펌프제어방식,지하수히트펌프대수", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    String HeatSource;
                    if (i == 0) { HeatSource = "외기 히트펌프"; } else if (i == 1) { HeatSource = "지열 히트펌프"; } else { HeatSource = "지하수 히트펌프"; }
                    if (Value[0][0 + 4 * i] != "")
                    {
                        SelectHP_nonsplit[i] = Value[0][0 + 4 * i];

                        if (SelectHP_nonsplit[i] != "" && SelectHP_nonsplit[i] != null)
                        {
                            Split_HP(SelectHP_nonsplit[i], HeatSource);

                            HPSupply_nonsplit[i] = Value[0][1 + 4 * i];
                            Split_HPSupply(HPSupply_nonsplit[i]);

                            HPControl_nonsplit[i] = Value[0][2 + 4 * i];
                            Split_HPControl(HPControl_nonsplit[i]);

                            HPNum_nonsplit[i] = Value[0][3 + 4 * i];
                            Split_HPNum(HPNum_nonsplit[i]);
                        }
                    }
                }

            }
            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "흡수식온수기번호,흡수식온수기대수", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SelectAS_nonsplit = Value[0][0];
                if (SelectAS_nonsplit != "" && SelectAS_nonsplit != null)
                {
                    Split_AS(SelectAS_nonsplit);

                    ASNum_nonsplit = Value[0][1];
                    Split_ASNum(ASNum_nonsplit);

                    HeatS_type = "수방식";
                }

            }
            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "지역난방번호", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                SelectDH_nonsplit = Value[0][0];

                if (SelectDH_nonsplit != "" && SelectDH_nonsplit != null)
                {
                    Split_DH(SelectDH_nonsplit);

                    HeatS_type = "수방식";
                }
            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "펌프유무,펌프방식,펌프1종류,펌프2종류,펌프1밸브,펌프2밸브,펌프1제어,펌프2제어,펌프1대수,펌프2대수,펌프1유량,펌프2유량,펌프1양정,펌프2양정", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                PumpUse = Value[0][0];
                if (PumpUse == "펌프 있음")
                {
                    PumpUse_comboBox.SelectedItem = PumpUse;
                    controllabel.Visible = false;
                    controlComboBox.Visible = false;
                    Pump_dataGridView.Visible = true;
                    ArrayList arr = new ArrayList();
                    arr = Split_(Value[0][1]);
                    PumpMethod_comboBox.SelectedItem = arr[0].ToString();
                    PumpMethod = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPumpMethod_comboBox.SelectedItem = arr[1].ToString();
                        GPumpMethod = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][2]);
                    Pump1 = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump1 = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][3]);
                    Pump2 = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump2 = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][4]);
                    Pump1Valve = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump1Valve = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][5]);
                    Pump2Valve = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump2Valve = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][6]);
                    Pump1Control = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump1Control = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][7]);
                    Pump2Control = arr[0].ToString();
                    if (arr.Count > 1)
                    {
                        GPump2Control = arr[1].ToString();
                    }
                    ///
                    arr = Split_(Value[0][8]);
                    Pump1Num = Convert.ToInt16(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump1Num = Convert.ToInt16(arr[1].ToString());
                    }
                    ///
                    arr = Split_(Value[0][9]);
                    Pump2Num = Convert.ToInt16(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump2Num = Convert.ToInt16(arr[1].ToString());
                    }
                    ///
                    arr = Split_(Value[0][10]);
                    Pump1Volume = Program.UTIL.ToDoubleOrZero(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump1Volume = Program.UTIL.ToDoubleOrZero(arr[1].ToString());
                    }
                    ///
                    arr = Split_(Value[0][11]);
                    Pump2Volume = Program.UTIL.ToDoubleOrZero(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump2Volume = Program.UTIL.ToDoubleOrZero(arr[1].ToString());
                    }
                    ///
                    arr = Split_(Value[0][12]);
                    Pump1Head = Program.UTIL.ToDoubleOrZero(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump1Head = Program.UTIL.ToDoubleOrZero(arr[1].ToString());
                    }
                    ///
                    arr = Split_(Value[0][13]);
                    Pump2Head = Program.UTIL.ToDoubleOrZero(arr[0].ToString());
                    if (arr.Count > 1)
                    {
                        GPump2Head = Program.UTIL.ToDoubleOrZero(arr[1].ToString());
                    }
                    ///
                    if (Pump1 != null && Pump1 != "")
                    {
                        string[][] Pump_Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + Pump1.ToString() + "'");
                        Pump1_textBox.Text = Pump_Value[0][0];
                        if (Pump_dataGridView.Rows.Count == 0)
                        {
                            Pump_dataGridView.Rows.Add();
                        }
                        Load_Pump_Table(0, Pump1);
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 0, 7, 1);
                        Pump_dataGridView.Rows[0].Cells[9].Value = Pump1Valve;
                        Pump_dataGridView.Rows[0].Cells[10].Value = Pump1Control;
                        Pump_dataGridView.Rows[0].Cells[11].Value = Pump1Num;
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 0, 11, 0);
                    }
                    if (Pump2 != null && Pump2 != "")
                    {
                        string[][] Pump_Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + Pump2.ToString() + "'");
                        Pump2_textBox.Text = Pump_Value[0][0];
                        if (Pump_dataGridView.Rows.Count == 1)
                        {
                            Pump_dataGridView.Rows.Add();
                        }
                        Load_Pump_Table(1, Pump2);
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 1, 7, 1);
                        Pump_dataGridView.Rows[1].Cells[9].Value = Pump2Valve;
                        Pump_dataGridView.Rows[1].Cells[10].Value = Pump2Control;
                        Pump_dataGridView.Rows[1].Cells[11].Value = Pump2Num;
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, 1, 11, 0);
                    }

                    if (GPump1 != null && GPump1 != "")
                    {
                        string[][] Pump_Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + GPump1.ToString() + "'");
                        GPump1_textBox.Text = Pump_Value[0][0];
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(Pump_dataGridView.Rows.Count - 1, GPump1);
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, Pump_dataGridView.Rows.Count - 1, 7, 1);
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[9].Value = GPump1Valve;
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[10].Value = GPump1Control;
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[11].Value = GPump1Num;
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, Pump_dataGridView.Rows.Count - 1, 11, 0);
                    }
                    if (GPump2 != null && GPump2 != "")
                    {
                        string[][] Pump_Value = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "명칭", "번호 = '" + GPump2.ToString() + "'");
                        GPump2_textBox.Text = Pump_Value[0][0];
                        Pump_dataGridView.Rows.Add();
                        Load_Pump_Table(Pump_dataGridView.Rows.Count - 1, GPump2);
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, Pump_dataGridView.Rows.Count - 1, 7, 1);
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[9].Value = GPump2Valve;
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[10].Value = GPump2Control;
                        Pump_dataGridView.Rows[Pump_dataGridView.Rows.Count - 1].Cells[11].Value = GPump2Num;
                        Program.UTIL.dataGridView_doubleComa(Pump_dataGridView, Pump_dataGridView.Rows.Count - 1, 11, 0);
                    }
                }
                else if (PumpUse != null && PumpUse != "펌프없음")
                {
                    string[] parts = Value[0][0].Split('+');
                    PumpUse = parts[0].Trim();                                  // "펌프"
                    string PumpControl = parts.Length > 1 ? parts[1].Trim() : "";
                    //PumpUse = 
                    PumpUse_comboBox.SelectedItem = PumpUse;
                    controllabel.Visible = true;
                    controlComboBox.Visible = true;
                    controlComboBox.SelectedItem = PumpControl;

                    Pump1Head = Program.UTIL.ToDoubleOrZero(Value[0][12]);
                    string[][] maxPipeLength = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "내장펌프최대배관길이", "번호 = '" + ID + "'");
                    MaxPipeLength = maxPipeLength.Length > 0 ? Program.UTIL.ToDoubleOrZero(maxPipeLength[0][0]) : 0;
                    if (MainSystem == "보일러")
                    {
                        Pump1Volume = Program.UTIL.ToDoubleOrZero(Value[0][10]);
                    }
                    PumpMethod_label.Visible = false;
                    PumpMethod_comboBox.Visible = false;
                    PumpMethod_comboBox.SelectedItem = null;

                    GPumpMethod_label.Visible = false;
                    GPumpMethod_comboBox.Visible = false;
                    GPumpMethod_comboBox.SelectedItem = null;

                    Pump_dataGridView.Columns.Clear();
                    ChangeVisble_Pump(null);
                }
                else //펌프없음
                {
                    PumpUse_comboBox.SelectedItem = PumpUse;
                    controllabel.Visible = false;
                    controlComboBox.Visible = false;
                    Pump_dataGridView.Visible = false;
                    PumpMethod_label.Visible = false;
                    PumpMethod_comboBox.Visible = false;
                }
            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "공급설비1종류,공급설비2종류,생산설비1제어,생산설비2제어,유량밸런스1,유량밸런스2", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                ce1Type = Value[0][0];
                ce1Type_comboBox.SelectedItem = ce1Type;

                ce2Type = Value[0][1];
                ce2Type_comboBox.SelectedItem = ce2Type;

                if (ce1Type != null && ce1Type != "")
                {
                    roomauto1_label.Visible = true;
                    roomauto1_ComboBox.Visible = true;
                    roomauto1 = Value[0][2];
                    roomauto1_ComboBox.SelectedItem = roomauto1;
                    hydr1 = Value[0][4];
                    hydr1_ComboBox.SelectedItem = hydr1;

                    Create_ce_Table();
                    Load_ce(ce1Type);
                    Load_ce1Zone(ce1Type);

                    for (int n = 0; n < ce_dataGridView.Rows.Count; n++)
                    {
                        String 존번호, 공급설비;
                        존번호 = ce_dataGridView.Rows[n].Cells[8].Value.ToString();
                        공급설비 = ce_dataGridView.Rows[n].Cells[1].Value.ToString();

                        string[][] CE_Value = Program.DB.getValue(DB.type.ProjDB, "Heating_ce_Form", "추가유형,가동시간", "난방시스템 = '" + ID + "' And 존번호 = '" + 존번호 + "' And 번호 = '" + 공급설비 + "'");
                        if (CE_Value.Length > 0)
                        {
                            ce_dataGridView.Rows[n].Cells[9].Value = CE_Value[0][0].ToString();
                            ce_dataGridView.Rows[n].Cells[10].Value = CE_Value[0][1].ToString();
                        }
                    }
                }

                if (ce2Type != null && ce2Type != "")
                {
                    roomauto2_label.Visible = true;
                    roomauto2_ComboBox.Visible = true;
                    roomauto2 = Value[0][3];
                    roomauto2_ComboBox.SelectedItem = roomauto2;
                    hydr2 = Value[0][5];
                    hydr2_ComboBox.SelectedItem = hydr2;

                    Load_ce(ce2Type);
                    Load_ce2Zone(ce2Type);
                    for (int n = 0; n < ce_dataGridView.Rows.Count; n++)
                    {
                        String 존번호, 공급설비;
                        존번호 = ce_dataGridView.Rows[n].Cells[8].Value.ToString();
                        공급설비 = ce_dataGridView.Rows[n].Cells[1].Value.ToString();

                        string[][] CE_Value = Program.DB.getValue(DB.type.ProjDB, "Heating_ce_Form", "추가유형,가동시간", "난방시스템 = '" + ID + "' And 존번호 = '" + 존번호 + "' And 번호 = '" + 공급설비 + "'");
                        if (CE_Value.Length > 0)
                        {
                            ce_dataGridView.Rows[n].Cells[9].Value = CE_Value[0][0].ToString();
                            ce_dataGridView.Rows[n].Cells[10].Value = CE_Value[0][1].ToString();
                        }
                    }
                }
            }

            Value = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "축열유무,축열펌프유무,축열펌프,축열용량", "번호 = '" + ID + "'");
            if (Value.Length > 0)
            {
                StorageUseInstall = Value[0][0].ToString();
                ArrayList arr = new ArrayList();
                arr = Split_(StorageUseInstall);
                StorageUse = arr[0].ToString();
                if (arr.Count > 1)
                {
                    StorageInstall = arr[1].ToString();
                }
                else StorageInstall = null;
                StorageUse_comboBox.SelectedItem = StorageUse;
                //저장펌프내용 수정
                StoragePumpUse = Value[0][1];
                StoragePump_comboBox.SelectedItem = StoragePumpUse;

                if (StoragePumpUse == "장비일람표") 
                {
                    StoragePump = Value[0][2];
                    string[][] pump = Program.DB.getValue(DB.type.ProjDB, "User_Pump", "동력", "번호 = '" + StoragePump + "'");
                    if (pump.Length > 0)
                    {
                        StoragePump_textBox.Text = pump[0][0].ToString();
                    }
                }
                else if(StoragePumpUse == "표준값")
                {
                    StoragePump = Value[0][2];
                }
                else StoragePump = null;
              
                if(StorageInstall == "생산설비와 다른실")
                {
                    SPipe_dataGridView.Visible = true;
                    SPipe_panel.Visible = true;
                    Create_Pipe_Table(SPipe_dataGridView);
                }
                else
                {
                    SPipe_dataGridView.Visible = false;
                    SPipe_panel.Visible = false;
                    //DB 지움
                    Program.DB.deleteValue(DB.type.ProjDB, "Distribution_Form", "번호 ='" + Num + "' AND 설비유형 = '난방저장'");
                }
                
                if (Value[0][3] != null && Value[0][3] != "")
                {
                    Vs = Program.UTIL.ToDoubleOrZero(Value[0][3]);
                    Vs_textBox.Text = Vs.ToString();
                    Program.UTIL.textBox_doubleComa(Vs_textBox, true, 3);
                }
            }
            //배관 정보 로드함
            Value = Program.DB.getValue(DB.type.ProjDB, "Distribution_Form", "번호", "번호 = '" + ID + "' And 설비유형 = '난방'");
            if (Value.Length > 0)
            {
                Pipe_dataGridView.Visible = true;
                Pipe_panel.Visible = true;
                Create_Pipe_Table(Pipe_dataGridView);
            }
            else
            {
                if (HeatS_type == "수방식")
                {
                    Pipe_dataGridView.Visible = true;
                    Pipe_panel.Visible = true;
                    Create_Pipe_Table(Pipe_dataGridView);
                }
                else if (StorageUse != "" && StorageUse != null && StorageUse != "축열탱크 없음")
                {
                    Pipe_dataGridView.Visible = true;
                    Pipe_panel.Visible = true;
                    Create_Pipe_Table(Pipe_dataGridView);
                }
                else
                {
                    Pipe_dataGridView.Visible = false;
                    Pipe_panel.Visible = false;
                }

            }
        }

        private ArrayList Split_(String nonSplit)
        {
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    ArrayList split = new ArrayList();

                    string[] token = nonSplit.Split('+');
                    split.Clear();
                    foreach (var item in token)
                    {
                        split.Add(item.ToString());
                    }
                    return split;
                }
                else
                {
                    ArrayList split = new ArrayList();

                    split.Clear();
                    split.Add(nonSplit);
                    return split;
                }
            }
            else { return null; }

        }

        #endregion

        #region 리셋 
        public void ResetForm(String ID) // 리스트에서 추가 버튼 클릭시 - 뷰 초기화
        {
            Num_textBox.Text = ID;
            Num = ID;
        }

        #endregion


        private void Boiler_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(Boiler_dataGridView.Rows[Boiler_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                Boiler_dataGridView.Rows.Remove(Boiler_dataGridView.Rows[Boiler_SelectRow]);
                SelectBoiler_nonsplit = null;
            }
        }

        private void HP_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(HP_dataGridView.Rows[HP_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                HP_dataGridView.Rows.Remove(HP_dataGridView.Rows[HP_SelectRow]);
                SelectHP_nonsplit = null;
            }
        }

        private void AS_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(AS_dataGridView.Rows[AS_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                AS_dataGridView.Rows.Remove(AS_dataGridView.Rows[AS_SelectRow]);
                SelectAS_nonsplit = null;
            }
        }

        private void DH_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(DH_dataGridView.Rows[DH_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                DH_dataGridView.Rows.Remove(DH_dataGridView.Rows[DH_SelectRow]);
                SelectDH_nonsplit = null;
            }
        }

        private void Solar_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(Solar_dataGridView.Rows[Solar_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                Solar_dataGridView.Rows.Remove(Solar_dataGridView.Rows[Solar_SelectRow]);
                SelectSolar_nonsplit = null;
            }
        }

        private void FC_Remove_button_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(FC_dataGridView.Rows[FC_SelectRow].Cells[1].Value.ToString() + "을 삭제 하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo) == DialogResult.Yes))
            {
                FC_dataGridView.Rows.Remove(FC_dataGridView.Rows[FC_SelectRow]);
                SelectFC_nonsplit = null;
            }
        }

        private void Boiler_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            Boiler_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            Boiler_SelectRow = e.RowIndex;
        }

        private void HP_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            HP_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            HP_SelectRow = e.RowIndex;
        }

        private void AS_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            AS_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            AS_SelectRow = e.RowIndex;
        }

        private void DH_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            DH_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            DH_SelectRow = e.RowIndex;
        }

        private void Solar_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            Solar_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            Solar_SelectRow = e.RowIndex;
        }

        private void FC_dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            FC_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            FC_SelectRow = e.RowIndex;
        }

        private void infoHeating_Click(object sender, EventArgs e)
        {
            string basePath = Program.gPath + "Manual\\1.contents\\19.Heating";

            // 경로가 존재하는지 확인
            if (Directory.Exists(basePath))
            {
                SlideViewer slideViewer = new SlideViewer(basePath);
                slideViewer.Show();
            }
            else
            {
                MessageBox.Show("The folder path does not exist.");
            }
        }

        #region 분배열손실 추가 작성
        //변수추가: double PipeIns_Lamda; string PipeIns, PipeD_SelectMode;
        //콤보박스항목추가:  Pipe_Diameter_ComboBox.Items.AddRange(new string[] { "표준", "직접" });
        //생산: 히트펌프 선택시, Pipe_panel과 Pipe_dataGridView visible on/off
        //저장: 축열탱크 유무에 따른 Pipe_panel과 Pipe_dataGridView visible on/off
        //reset항목추가: dataGridView 초기화, string항목null처리함
        //load항목추가: 배관정보로드 (실외기인경우 Pipe_panel과 데이터그리드뷰 숨김, 그외에는 활성화)
        //save항목 추가: PipeSave()추가함
        private void Pipe_Length_button_Click(object sender, EventArgs e)
        {
            if (PipeIns_textBox.Text == null || PipeIns_textBox.Text == "")
            {
                MessageBox.Show("배관 단열재를 먼저 선택해 주세요");
                return;
            }

            Pipe_Length PL = new Pipe_Length(Num, "난방", hasBuiltInPump: PumpUse != null && PumpUse != "펌프 있음");
            DialogResult result = PL.ShowDialog();

            if (result == DialogResult.OK)
            {
                if (PL.MaxPipeLength > 0)
                {
                    MaxPipeLength = PL.MaxPipeLength;
                }
                Create_Pipe_Table(Pipe_dataGridView);
            }
        }
        private void Create_Pipe_Table(DataGridView dgv)
        {
            dgv.Columns.Clear();
            dgv.Rows.Clear();
            new StackedHeaderDecorator(dgv, DataGridViewAutoSizeColumnsMode.Fill);

            dgv.Columns.Add("A0", "구분"); //주배관, 수직배관, 분기관
            dgv.Columns.Add("A1", "길이[m]"); //위에서 직접입력 또는 표준값 적용하면 작성되도록 이벤트 발생
            dgv.Columns.Add("A2", "배관외경[mm]");//위에서 직접입력 또는 표준값 적용하면 작성되도록 이벤트 발생
            dgv.Columns.Add("A3", "단열재"); //선택툴로 이동됨
            dgv.Columns.Add("A4", "열전도율[W/m∙K]");
            dgv.Columns.Add("A5", "단열재 두께[mm]");
            dgv.Columns.Add("A6", "배관선형열관류율[W/m∙K]");

            dgv.Columns[0].Width = 60;
            dgv.Columns[1].Width = 100;
            dgv.Columns[2].Width = 100;
            dgv.Columns[3].Width = 100;
            dgv.Columns[4].Width = 100;
            dgv.Columns[5].Width = 100;
            dgv.Columns[6].Width = 160;

            dgv.ReadOnly = false;

            if (dgv == Pipe_dataGridView)
            {
                Load_Pipe_Table("난방"); //type 난방저장,난방
            }
            else if (dgv == SPipe_dataGridView)
            {
                Load_Pipe_Table("난방저장");
            }
        }
        //배관길이 표 로드
        private void Load_Pipe_Table(string type)
        {
            if (type == "난방")
            {
                Pipe_dataGridView.Rows.Clear();
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "Distribution_Form", "번호,단열재,열전도율,적용방법", "번호 ='" + Num + "' And 설비유형 = '" + type + "'");
                if (User_Value.Length > 0)
                {
                    if (User_Value[0][1] != null && User_Value[0][1] != "")
                    {
                        PipeIns = User_Value[0][1].ToString();
                        PipeIns_textBox.Text = PipeIns;
                    }
                    if (User_Value[0][2] != null && User_Value[0][2] != "")
                    {
                        PipeIns_Ramda = Program.UTIL.ToDoubleOrZero(User_Value[0][2].ToString());
                        PipeIns_Ramda_textBox.Text = User_Value[0][2].ToString();
                    }
                    if (User_Value[0][3] != null && User_Value[0][3] != "")
                    {
                        PipeD_SelectMode = User_Value[0][3].ToString();
                        PipeInsD_ComboBox.SelectedIndexChanged -= PipeInsD_ComboBox_SelectedIndexChanged;
                        PipeInsD_ComboBox.Text = PipeD_SelectMode;
                        PipeInsD_ComboBox.SelectedIndexChanged += PipeInsD_ComboBox_SelectedIndexChanged;
                    }
                }
            }
            else if (type == "난방저장")
            {
                SPipe_dataGridView.Rows.Clear();
                string[][] User_Value = Program.DB.getValue(DB.type.ProjDB, "Distribution_Form", "번호,단열재,열전도율,적용방법", "번호 ='" + Num + "' And 설비유형 = '" + type + "'");
                if (User_Value.Length > 0)
                {
                    if (User_Value[0][1] != null && User_Value[0][1] != "")
                    {
                        SPipeIns = User_Value[0][1].ToString();
                        SPipeIns_textBox.Text = SPipeIns;
                    }
                    if (User_Value[0][2] != null && User_Value[0][2] != "")
                    {
                        SPipeIns_Ramda = Program.UTIL.ToDoubleOrZero(User_Value[0][2].ToString());
                        SPipeIns_Ramda_textBox.Text = User_Value[0][2].ToString();
                    }
                    if (User_Value[0][3] != null && User_Value[0][3] != "")
                    {
                        SPipeD_SelectMode = User_Value[0][3].ToString();
                        SPipeInsD_ComboBox.SelectedIndexChanged -= SPipeInsD_ComboBox_SelectedIndexChanged;
                        SPipeInsD_ComboBox.Text = SPipeD_SelectMode;
                        SPipeInsD_ComboBox.SelectedIndexChanged += SPipeInsD_ComboBox_SelectedIndexChanged;
                    }
                }
            }
            string 배관유형;
            for (int k = 0; k < 3; k++)
            {
                if (k == 0) 배관유형 = "주배관";
                else if (k == 1) 배관유형 = "수직배관";
                else 배관유형 = "분기관";

                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "Distribution_Form", "배관유형,배관길이,배관외경,단열재,열전도율,단열두께", "번호 ='" + Num + "' And 배관유형='" + 배관유형 + "' And 설비유형 = '" + type + "'");
                if (Value.Length > 0 && type == "난방")
                {
                    Pipe_dataGridView.Rows.Add();
                    for (int i = 0; i < 6; i++)
                    {
                        Pipe_dataGridView.Rows[k].Cells[i].Value = Value[0][i].ToString();
                    }
                }
                else if (Value.Length > 0 && type == "난방저장")
                {
                    SPipe_dataGridView.Rows.Add();
                    for (int i = 0; i < 6; i++)
                    {
                        SPipe_dataGridView.Rows[k].Cells[i].Value = Value[0][i].ToString();
                    }
                }
            }
        }
        public static double GetPipeOuterDiameter(double flowRate, string pipeType)
        {
            // {외경, 개별관 최대유량, 주관 최대유량}
            double[,] pipeTable = new double[,]
            {
                //  외경    분기관      주배관,수직배관
                {  17.2,    130,      double.NaN },
                {  21.3,    250,        300 },
                {  26.9,    500,        700 },
                {  33.7,   1000,       1200 },
                {  42.4,   2000,       2500 },
                {  48.3,   2800,       3800 },
                {  60.3,   5000,       7000 },
                {  76.1,   9000,      12000 },
                {  88.9,  14000,      18000 },
                { 114.3,  double.NaN, 35000 },
                { 139.7,  double.NaN, 55000 },
                { 168.3,  double.NaN, 90000 },
            };

            int col = (pipeType == "분기관") ? 1 : 2;
            for (int i = 0; i < pipeTable.GetLength(0); i++)
            {
                double limit = pipeTable[i, col];
                if (double.IsNaN(limit)) continue; // "-" 항목 건너뜀
                if (flowRate <= limit)
                    return pipeTable[i, 0]; // 외경 반환
            }
            return -1; // 범위 초과 (표에 없음)
        }
        private void Pipe_Save()
        {
            bool hasPipeData = false;
            for (int i = 0; i < Pipe_dataGridView.Rows.Count; i++)
            {
                if (!Pipe_dataGridView.Rows[i].IsNewRow && !string.IsNullOrWhiteSpace(Pipe_dataGridView.Rows[i].Cells[0].Value?.ToString()))
                {
                    hasPipeData = true;
                    break;
                }
            }
            if (!hasPipeData) { return; }
            if (!string.IsNullOrWhiteSpace(PipeInsD_ComboBox.Text))
            {
                PipeD_SelectMode = PipeInsD_ComboBox.Text;
            }
            else
            {
                MessageBox.Show("배관외경 계산 유형을 선택해 주세요");
                return;
            }
            if (Num != "" && Num != null)
            {
                Program.DB.deleteValue(DB.type.ProjDB, "Distribution_Form", "번호 ='" + Num + "' AND 설비유형 = '난방'");
                string[] 항목 = new string[7];
                foreach (DataGridViewRow selectrow in Pipe_dataGridView.Rows)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        항목[i] = GetCellValueOrNull(selectrow.Cells[i].Value);
                    }
                    Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관길이,배관외경,단열재,열전도율,단열두께,선형열관류율,적용방법",
                            "'" + Num + "','난방','" + 항목[0] + "', '" + 항목[1] + "','" + 항목[2] + "', '" + 항목[3] + "', '" + 항목[4] + "', '" + 항목[5] + "','" + 항목[6] + "','" + PipeD_SelectMode + "'", "번호,설비유형,배관유형");
                }
            }
        }
        private string GetCellValueOrNull(object value)
        {
            if (value == null || value == DBNull.Value)
                return null;

            return value.ToString();
        }
        private void PipeInsD_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            double tempDiffer, ceNumber; //냉수 온도차와 공급설비 개수
            string Lv_pipe, Ls_pipe, La_pipe;
            PipeD_SelectMode = PipeInsD_ComboBox.SelectedItem.ToString();
            if (PipeD_SelectMode == "표준")
            {
                Pipe_Diameter PD = new Pipe_Diameter("온수");
                DialogResult result = PD.ShowDialog();
                if (result == DialogResult.OK)
                {

                    tempDiffer = PD._tempDiffer;
                    ceNumber = PD._ceNumber;

                    double lvWW = Qh_max / (0.001163 * tempDiffer);
                    double laWW = Qh_max / (0.001163 * tempDiffer) / ceNumber;

                    Lv_pipe = GetPipeOuterDiameter(lvWW, "주배관").ToString();
                    Ls_pipe = Lv_pipe;
                    La_pipe = Math.Min(GetPipeOuterDiameter(laWW, "분기관"), GetPipeOuterDiameter(lvWW, "주배관")).ToString();

                    Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','주배관', '" + Lv_pipe + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
                    Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','수직배관', '" + Ls_pipe + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
                    Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','분기관', '" + La_pipe + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
                }
            }
            else if (PipeD_SelectMode == "직접")
            {
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','주배관', '" + null + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','수직배관', '" + null + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방','분기관', '" + null + "','" + PipeIns + "','" + PipeIns_Ramda_textBox.Text + "','" + PipeD_SelectMode + "'", "번호,배관유형");
            }
            Load_Pipe_Table("난방");
        }
        private void Pipe_dataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                try
                {
                    if (e.ColumnIndex == 5 || e.ColumnIndex == 2 || e.ColumnIndex == 4)
                    {
                        if (double.TryParse(Pipe_dataGridView.Rows[e.RowIndex].Cells[2].Value?.ToString(), out double di) &&
                            double.TryParse(Pipe_dataGridView.Rows[e.RowIndex].Cells[4].Value?.ToString(), out double lamda) &&
                            double.TryParse(Pipe_dataGridView.Rows[e.RowIndex].Cells[5].Value?.ToString(), out double da))
                        {
                            double _di = di / 1000;
                            double _da = 2 * (da / 1000) + _di;
                            double term1 = (1.0 / (2.0 * lamda)) * Math.Log(_da / _di);
                            double term2 = 1.0 / (8 * _da);
                            Pipe_dataGridView.Rows[e.RowIndex].Cells[6].Value = (Math.PI / (term1 + term2)).ToString("0.000");
                        }
                        else Pipe_dataGridView.Rows[e.RowIndex].Cells[6].Value = "";
                    }
                }
                catch { }
            }
        }
        private void PipeIns_button_Click(object sender, EventArgs e)
        {
            PipeIns_textBox.Text = null;
            PipeIns_Ramda_textBox.Text = null;
            MaterialDB InsDB_form = new MaterialDB();
            DialogResult result = InsDB_form.ShowDialog();
            if (result == DialogResult.OK)
            {
                PipeIns = InsDB_form.Select[1];
                PipeIns_Ramda = Program.UTIL.ToDoubleOrZero(InsDB_form.Select[4]);
            }
            PipeIns_textBox.Text = PipeIns;
            PipeIns_Ramda_textBox.Text = PipeIns_Ramda.ToString("0.000");

            string 배관유형;
            for (int k = 0; k < 3; k++)
            {
                if (k == 0) 배관유형 = "주배관";
                else if (k == 1) 배관유형 = "수직배관";
                else 배관유형 = "분기관";
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,단열재,열전도율", "'" + Num + "','난방','" + 배관유형 + "','" + PipeIns + "', '" + InsDB_form.Select[4] + "'", "번호,배관유형");
            }
            Create_Pipe_Table(Pipe_dataGridView);
        }
        #endregion
        private void theta_flw_textBox_TextChanged(object sender, EventArgs e)
        {
            if (double.TryParse(theta_flw_textBox.Text, out double value))
            {
                theta_flw = value;
            }
        }
        private void theta_ret_textBox_TextChanged(object sender, EventArgs e)
        {
            if (double.TryParse(theta_ret_textBox.Text, out double value))
            {
                theta_ret = value;
            }
        }
        #region//저장부분 배관열손실
        private void SPipeIns_button_Click(object sender, EventArgs e)
        {
            SPipeIns_textBox.Text = null;
            SPipeIns_Ramda_textBox.Text = null;
            MaterialDB InsDB_form = new MaterialDB();
            DialogResult result = InsDB_form.ShowDialog();
            if (result == DialogResult.OK)
            {
                SPipeIns = InsDB_form.Select[1];
                SPipeIns_Ramda = Program.UTIL.ToDoubleOrZero(InsDB_form.Select[4]);
            }
            SPipeIns_textBox.Text = SPipeIns;
            SPipeIns_Ramda_textBox.Text = SPipeIns_Ramda.ToString("0.000");

            string 배관유형;
            for (int k = 0; k < 3; k++)
            {
                if (k == 0) 배관유형 = "주배관";
                else if (k == 1) 배관유형 = "수직배관";
                else 배관유형 = "분기관";
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,단열재,열전도율", "'" + Num + "','난방저장','" + 배관유형 + "','" + SPipeIns + "', '" + SPipeIns_Ramda.ToString("0.000") + "'", "번호,배관유형");
            }
            Create_Pipe_Table(SPipe_dataGridView);
        }
        private void SPipe_Length_button_Click(object sender, EventArgs e)
        {
            if (SPipeIns_textBox.Text == null || SPipeIns_textBox.Text == "")
            {
                MessageBox.Show("배관 단열재를 먼저 선택해 주세요");
                return;
            }

            Pipe_Length PL = new Pipe_Length(Num, "난방저장", hasBuiltInPump: PumpUse == "설비내장_유량밸런스적용" || PumpUse == "설비내장_유량밸런스미적용");
            DialogResult result = PL.ShowDialog();

            if (result == DialogResult.OK)
            {
                if (PL.MaxPipeLength > 0)
                {
                    MaxPipeLength = PL.MaxPipeLength;
                }
                Create_Pipe_Table(SPipe_dataGridView);
            }
        }
        private void SPipeInsD_ComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            double tempDiffer, ceNumber; //냉수 온도차와 공급설비 개수
            string Lv_pipe, Ls_pipe, La_pipe;
            SPipeD_SelectMode = SPipeInsD_ComboBox.SelectedItem.ToString();
            if (SPipeD_SelectMode == "표준")
            {
                tempDiffer = 5;
                ceNumber = 1;

                double lvWW = Qh_max / (0.001163 * tempDiffer);
                double laWW = Qh_max / (0.001163 * tempDiffer) / ceNumber;

                Lv_pipe = GetPipeOuterDiameter(lvWW, "주배관").ToString();
                Ls_pipe = Lv_pipe;
                La_pipe = Math.Min(GetPipeOuterDiameter(laWW, "분기관"), GetPipeOuterDiameter(lvWW, "주배관")).ToString();

                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','주배관', '" + Lv_pipe + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','수직배관', '" + Ls_pipe + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','분기관', '" + La_pipe + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");

            }
            else if (SPipeD_SelectMode == "직접")
            {
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','주배관', '" + null + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','수직배관', '" + null + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
                Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관외경,단열재,열전도율,적용방법", "'" + Num + "','난방저장','분기관', '" + null + "','" + SPipeIns + "','" + SPipeIns_Ramda_textBox.Text + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
            }
            Load_Pipe_Table("난방저장");
        }
        private void SPipe_dataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                try
                {
                    if (e.ColumnIndex == 5 || e.ColumnIndex == 2 || e.ColumnIndex == 4)
                    {
                        if (double.TryParse(SPipe_dataGridView.Rows[e.RowIndex].Cells[2].Value?.ToString(), out double di) &&
                            double.TryParse(SPipe_dataGridView.Rows[e.RowIndex].Cells[4].Value?.ToString(), out double lamda) &&
                            double.TryParse(SPipe_dataGridView.Rows[e.RowIndex].Cells[5].Value?.ToString(), out double da))
                        {
                            double _di = di / 1000;
                            double _da = 2 * (da / 1000) + _di;
                            double term1 = (1.0 / (2.0 * lamda)) * Math.Log(_da / _di);
                            double term2 = 1.0 / (8 * _da);
                            SPipe_dataGridView.Rows[e.RowIndex].Cells[6].Value = (Math.PI / (term1 + term2)).ToString("0.000");
                        }
                        else SPipe_dataGridView.Rows[e.RowIndex].Cells[6].Value = "";
                    }
                }
                catch { }
            }
        }
        private void SPipe_Save()
        {
            bool hasPipeData = false;
            for (int i = 0; i < SPipe_dataGridView.Rows.Count; i++)
            {
                if (!SPipe_dataGridView.Rows[i].IsNewRow && !string.IsNullOrWhiteSpace(SPipe_dataGridView.Rows[i].Cells[0].Value?.ToString()))
                {
                    hasPipeData = true;
                    break;
                }
            }
            if (!hasPipeData) { return; }
            if (!string.IsNullOrWhiteSpace(SPipeInsD_ComboBox.Text))
            {
                SPipeD_SelectMode = SPipeInsD_ComboBox.Text;
            }
            else
            {
                MessageBox.Show("배관외경 계산 유형을 선택해 주세요");
                return;
            }
            if (Num != "" && Num != null)
            {
                Program.DB.deleteValue(DB.type.ProjDB, "Distribution_Form", "번호 ='" + Num + "' AND 설비유형 = '난방저장'");
                string[] 항목 = new string[7];
                foreach (DataGridViewRow selectrow in SPipe_dataGridView.Rows)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        항목[i] = GetCellValueOrNull(selectrow.Cells[i].Value);
                    }
                    Program.DB.setValue(DB.type.ProjDB, "Distribution_Form", "번호,설비유형,배관유형,배관길이,배관외경,단열재,열전도율,단열두께,선형열관류율,적용방법",
                            "'" + Num + "','난방저장','" + 항목[0] + "', '" + 항목[1] + "','" + 항목[2] + "', '" + 항목[3] + "', '" + 항목[4] + "', '" + 항목[5] + "','" + 항목[6] + "','" + SPipeD_SelectMode + "'", "번호,설비유형,배관유형");
                }
            }
        }
        #endregion
    }
}
