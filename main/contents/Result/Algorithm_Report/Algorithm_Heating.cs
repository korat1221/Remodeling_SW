using Microsoft.Web.WebView2.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace main.contents.Result
{
    public partial class Algorithm_Heating : Form
    {
        bool scriptable = false;
        public Algorithm_Heating()
        {
            InitializeComponent(); this.Font = new Font(UTIL.Families[0], 9.75F, FontStyle.Regular);

            InitializeAsync();
        }
        async void InitializeAsync()
        {
            await webView21.EnsureCoreWebView2Async(null);
            webView21.CoreWebView2.WebMessageReceived += OnJSMessage;
            webView21.CoreWebView2.NavigationCompleted += OnNaviCompleted;
        }
        void OnJSMessage(object sender, CoreWebView2WebMessageReceivedEventArgs args)
        {
            try
            {
                String s = args.TryGetWebMessageAsString();
            }
            catch (Exception ex)
            {

            }
        }
        void OnNaviCompleted(object sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            scriptable = true;
        }
        public void runScript(string script)
        {
            if (scriptable)
            {
                webView21.CoreWebView2.ExecuteScriptAsync(script);
            }
        }

        public void LoadData(string ID)            // 리스트에서 항목 더블 클릭시 - 뷰를 ID 의 getValue 값으로 채우기
        {
            string[][] 번호 = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호", "");
            runScript(GetReportScript(번호));
        }

        internal string GetReportScript(string[][] 번호)
        {
            string s, s2;
            string charts = "";
            List<object> items = new List<object>();
            List<object> data = new List<object>();
            List<object>[] FormData = new List<object>[30];
            List<object>[] ZoneData = new List<object>[30];
            List<object>[] ZahuData = new List<object>[30];
            List<object>[] SourceData = new List<object>[30];
            List<object>[] AnnualData = new List<object>[30];
            List<object>[] PumpData = new List<object>[30];
            List<object>[] ZoneMthData = new List<object>[100];
            List<object>[] ZahuMthData = new List<object>[100];
            List<object>[] MthData = new List<object>[100];
            List<object>[] WMthData = new List<object>[100];
            List<object> HeatingLayersData = new List<object>();
            List<string> chart_nd = new List<string>();
            List<string> chart_ce = new List<string>();
            List<string> chart_d = new List<string>();
            List<string> chart_s = new List<string>();
            List<string> chart_g = new List<string>();
            List<string> chart_f = new List<string>();
            int i = -1;
            while (++i < 30)
            {
                FormData[i] = new List<object>();
                ZoneData[i] = new List<object>();
                ZahuData[i] = new List<object>();
                SourceData[i] = new List<object>();
                AnnualData[i] = new List<object>();
                PumpData[i] = new List<object>();
            }
            i = -1;
            while (++i < 100)
            {
                ZoneMthData[i] = new List<object>();
                ZahuMthData[i] = new List<object>();
                MthData[i] = new List<object>();
                WMthData[i] = new List<object>();
            }

            i = -1;
            while (++i < 번호.Length)
            {
                string Num = 번호[i][0]; string MainSystem = "", sub1 ="-", sub2 ="-";
                double power = 0; double count = 0; double eta = 0; string systemnum = ""; string etaunit = "";
                items.Add("Algorithm_Heating.html"); // 예시 코드: 메인 메뉴 동적 할당
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트번호");
                if (Value.Length > 0)
                {
                    FormData[0].Add(new { idx = i, val = Value[0][0] }); //프로젝트번호
                }
                FormData[1].Add(new { idx = i, val = Num }); //그림번호
                FormData[2].Add(new { idx = i, val = Num }); //번호
                HeatingLayersData.Add(new { idx = i, val = BuildHeatingImageLayers(Num) });
                #region 주요정보
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select 명칭,주요설비,보조설비1,보조설비2,공급온도,환수온도 From HeatingSystem_Form Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    FormData[3].Add(new { idx = i, val = Value[0][0] });
                    MainSystem = Value[0][1];
                    FormData[4].Add(new { idx = i, val = MainSystem });
                    sub1 = Value[0][2] != "" ? Value[0][2] : "-";
                    FormData[5].Add(new { idx = i, val = sub1 });
                    sub2 = Value[0][3] != "" ? Value[0][3] : "-";
                    FormData[6].Add(new { idx = i, val = sub2 });
                    FormData[7].Add(new { idx = i, val = Value[0][4] + "/" + Value[0][5] });
                    double PipeLength = 0;
                    string[][] 배관 = Program.DB.getValue(DB.type.ProjDB, "Distribution_Form", "배관길이", "번호 = '" + Num + "' and 설비유형='난방'");
                    for (int p = 0; p < 배관.Length; p++)
                    {
                        PipeLength += Program.UTIL.ToDoubleOrZero(배관[p][0]);
                    }
                    FormData[8].Add(new { idx = i, val = Program.UTIL.doubleComa(PipeLength.ToString(), 1) });
                }
                string[][] List = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러종류,외기히트펌프번호,흡수식온수기번호,지역난방번호,태양열번호,지열히트펌프번호,지하수히트펌프번호", "번호='" + Num + "'");
                string[][] count_ = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러대수,외기히트펌프대수,흡수식온수기대수,지역난방번호,모듈개수,지열히트펌프대수,지하수히트펌프대수", "번호='" + Num + "'");
                if (List.Length > 0 && count_.Length > 0)
                {

                    string[][] SystemValue = null;
                    if (MainSystem == "보일러")
                    {
                        systemnum = List[0][3];
                        etaunit = "%";
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + systemnum + "'");
                        count = count_[0][3] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][3]) : 0;                        
                    }
                    else if (MainSystem == "외기 히트펌프")
                    {
                        systemnum = List[0][4];
                        etaunit = "W/W";
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "난방정격용량,난방정격COP", "번호 ='" + systemnum + "'");
                        count = count_[0][4] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][4]) : 0;
                    }
                    else if (MainSystem == "흡수식온수기")
                    {
                        systemnum = List[0][5];
                        etaunit = "W/W";
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "난방용량,난방성능", "번호 ='" + systemnum + "'");
                        count = count_[0][5] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][5]) : 0; ;
                    }
                    else if (MainSystem == "지역난방")
                    {
                        systemnum = List[0][6];
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + systemnum + "'");
                        count = count_[0][6] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][6]) : 0;
                    }
                    else if (MainSystem == "지열 히트펌프")
                    {
                        systemnum = List[0][8];
                        etaunit = "W/W";
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "난방정격용량,난방정격COP", "번호 ='" + systemnum + "'");
                        count = count_[0][8] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][8]) : 0;
                    }
                    else if (MainSystem == "지하수 히트펌프")
                    {
                        systemnum = List[0][9];
                        etaunit = "W/W";
                        SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "난방정격용량,난방정격COP", "번호 ='" + systemnum + "'");
                        count = count_[0][9] != "" ? Program.UTIL.ToDoubleOrZero(count_[0][9]) : 0;
                    }

                    if (SystemValue.Length > 0)
                    {
                        power = SystemValue[0][0] != "" ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : 0;
                        if (SystemValue[0].Length > 1)
                        {
                            eta = SystemValue[0][1] != "" ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : 0;
                        }
                    }
                }
                FormData[9].Add(new { idx = i, val = Program.UTIL.doubleComa((power*count).ToString(),1) });
                FormData[10].Add(new { idx = i, val = Program.UTIL.doubleComa(power.ToString(), 1) });
                FormData[11].Add(new { idx = i, val = Program.UTIL.doubleComa(eta.ToString(), 1) });
                FormData[12].Add(new { idx = i, val = count.ToString("0") });
                FormData[13].Add(new { idx = i, val = systemnum });
                FormData[14].Add(new { idx = i, val = etaunit });
                FormData[15].Add(new { idx = i, val = Num + ". 난방 에너지소요량 검토 보고서" }); //title
                #endregion

                ArrayList ZoneZahu = new ArrayList();//존과 공조존 모두
                ArrayList splitzone = new ArrayList();
                ArrayList splitAHU_Zone = new ArrayList();
                #region 존정보
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select 존,공조기 From heatingSystem_Form Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    splitzone = Split_(Value[0][0]);
                    ZoneData[0].Add(new { idx = i, val = splitzone.Count });
                    string[][] ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Sum(Qhb_z) From heatingSystem_Result Where 번호='" + Num + "'");
                    if (ZoneValue.Length > 0)
                    {
                        ZoneData[1].Add(new { idx = i, val = Program.UTIL.doubleComa(ZoneValue[0][0], 0) });
                    }
                    double Zmax = 0; double ZArea = 0.00000001;
                    for(int a=0; a<splitzone.Count; a++)
                    {
                        ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Distinct Q_max From Zone_52016_Result Where 존번호='" + splitzone[a].ToString() + "' and 난방_냉방='난방'");
                        if (ZoneValue.Length > 0)
                        {
                            Zmax += Program.UTIL.ToDoubleOrZero(ZoneValue[0][0]);
                        }
                        ZoneValue = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적", "존번호='" + splitzone[a].ToString() + "'");
                        if (ZoneValue.Length > 0)
                        {
                            ZArea += Program.UTIL.ToDoubleOrZero(ZoneValue[0][0]);
                        }
                    }
                    ZoneData[2].Add(new { idx = i, val = Program.UTIL.doubleComa((Zmax/1000).ToString(), 1) });
                    ZoneData[5].Add(new { idx = i, val = Program.UTIL.doubleComa((ZArea).ToString(), 1) });
                    ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Distinct 종류 From Heating_ce_Form Where 난방시스템='" + Num + "' and 구분 <> '공조형'");
                   if(ZoneValue.Length > 0)
                    {
                        ZoneData[3].Add(new { idx = i, val = ZoneValue[0][0] });
                    }
                    if (ZoneValue.Length > 1)
                    {
                        ZoneData[4].Add(new { idx = i, val = ZoneValue[1][0] });
                    }
                }
                #endregion
                #region 공조존정보
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select 존,공조기 From heatingSystem_Form Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    ArrayList splitAHU = new ArrayList();
                    if (Value[0][1] != "")
                    { splitAHU = Split_(Value[0][1]); }
                    ZahuData[0].Add(new { idx = i, val = splitAHU.Count });
                    string[][] ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Sum(Qhb_ahu) From heatingSystem_Result Where 번호='" + Num + "'");
                    if (ZoneValue.Length > 0)
                    {
                        ZahuData[1].Add(new { idx = i, val = Program.UTIL.doubleComa(ZoneValue[0][0], 0) });
                    }
                    double Zmax = 0; double ZArea = 0.00000001;
                    for (int a = 0; a < splitAHU.Count; a++)
                    {
                        ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Distinct a.Q_max, b.존번호,b.순바닥면적 From Zone_52016_Result as a Inner Join ZoneGeneral_Form as b on a.존번호=b.존번호 Where b.선택열회수기='" + splitAHU[a].ToString() + "' and a.난방_냉방='난방' and 월='1월' and not b.선택열회수기=''");
                        if (ZoneValue.Length > 0)
                        {
                            for(int aa=0; aa<ZoneValue.Length; aa++)
                            {
                                Zmax += Program.UTIL.ToDoubleOrZero(ZoneValue[aa][0]);
                                splitAHU_Zone.Add(ZoneValue[aa][1]);
                                ZArea += Program.UTIL.ToDoubleOrZero(ZoneValue[aa][2]);

                            }
                        }
                    }
                    ZahuData[2].Add(new { idx = i, val = Program.UTIL.doubleComa((Zmax / 1000).ToString(), 1) });
                    ZahuData[5].Add(new { idx = i, val = Program.UTIL.doubleComa((ZArea).ToString(), 1) });
                    ZoneValue = Program.DB.querySQL(DB.type.ProjDB, "Select Distinct 종류 From Heating_ce_Form Where 난방시스템='" + Num + "' and 구분 = '공조형'");
                    if (ZoneValue.Length > 0)
                    {
                        ZahuData[3].Add(new { idx = i, val = ZoneValue[0][0] });
                    }
                    if (ZoneValue.Length > 1)
                    {
                        ZahuData[4].Add(new { idx = i, val = ZoneValue[1][0] });
                    }
                    foreach (var item in splitzone)
                    {
                        if (!ZoneZahu.Contains(item))
                        {
                            ZoneZahu.Add(item);
                        }
                    }

                    // B의 요소도 중복 없이 C에 추가
                    foreach (var item in splitAHU_Zone)
                    {
                        if (!ZoneZahu.Contains(item))
                        {
                            ZoneZahu.Add(item);
                        }
                    }
                }
                #endregion

                #region 연간정보 
                double ZoneZahu_Area = 0.00000001;
                for(int a=0; a< ZoneZahu.Count; a++)
                {
                    string[][] Z = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form","순바닥면적", "존번호='" + ZoneZahu[a].ToString() +"'");
                    if(Z.Length>0)
                    {
                        ZoneZahu_Area += Program.UTIL.ToDoubleOrZero(Z[0][0]);
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  sum(Qhb_mth_sum),  sum(Qh_ce),  sum(Qh_d), sum(Qh_s),  sum(Qh_gen), sum(Qh_f),sum(Wh_ce),sum(Wh_d),sum(Wh_s),sum(Wh_g),연료 From HeatingSystem_Result Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    double ce = 0, d = 0, st = 0, g = 0, f = 0;

                    ce = (Program.UTIL.ToDoubleOrZero(Value[0][1]) + Program.UTIL.ToDoubleOrZero(Value[0][6])) / ZoneZahu_Area;
                    d = (Program.UTIL.ToDoubleOrZero(Value[0][2]) + Program.UTIL.ToDoubleOrZero(Value[0][7])) / ZoneZahu_Area;
                    st = (Program.UTIL.ToDoubleOrZero(Value[0][3]) + Program.UTIL.ToDoubleOrZero(Value[0][8])) / ZoneZahu_Area;
                    g = (Program.UTIL.ToDoubleOrZero(Value[0][4]) + Program.UTIL.ToDoubleOrZero(Value[0][9])) / ZoneZahu_Area;
                    AnnualData[0].Add(new { idx = i, val = Program.UTIL.doubleComa((Program.UTIL.ToDoubleOrZero(Value[0][0])/ZoneZahu_Area).ToString(), 1) });
                    AnnualData[1].Add(new { idx = i, val = Program.UTIL.doubleComa(ce.ToString(), 1) });
                    AnnualData[2].Add(new { idx = i, val = Program.UTIL.doubleComa(d.ToString(), 1) });
                    AnnualData[3].Add(new { idx = i, val = Program.UTIL.doubleComa(st.ToString(), 1) });
                    AnnualData[4].Add(new { idx = i, val = Program.UTIL.doubleComa(g.ToString(), 1) });
                    double w = 0;
                    for(int a=6; a<10; a++)
                    {
                        w += Value[0][a]!="" ? Program.UTIL.ToDoubleOrZero(Value[0][a]) : 0;
                    }
                    w = w / ZoneZahu_Area;
                    f= (Program.UTIL.ToDoubleOrZero(Value[0][5]) + w) / ZoneZahu_Area;
                    AnnualData[5].Add(new { idx = i, val = Program.UTIL.doubleComa(f.ToString(), 1) });

                    AnnualData[6].Add(new { idx = i, val = Program.UTIL.doubleComa(w.ToString(), 0) });
                    double primary = 0, kgco2 = 0;
                    if (Value[0][10] == "전기")
                    {
                        primary = (Program.UTIL.ToDoubleOrZero(Value[0][5]) + w) * 2.75;
                        kgco2 = (Program.UTIL.ToDoubleOrZero(Value[0][5]) + w) * 0.4747 / 1000000 * 1000 * 1000;
                    }
                    else
                    {
                        primary = Program.UTIL.ToDoubleOrZero(Value[0][5]) * 1.1 + w * 2.75;
                        kgco2 = Program.UTIL.ToDoubleOrZero(Value[0][5]) * 0.4747 / 1000000 * 1000 * 1000 + w / 38.9 / 0.277778 * 38.5 * 15.236 / 1000000 * 44 / 12 * 1000 / 1000 * 1000;
                    }
                    primary = primary / ZoneZahu_Area;
                    kgco2 = kgco2 / ZoneZahu_Area;
                    AnnualData[7].Add(new { idx = i, val = primary.ToString("0.0") });
                    AnnualData[8].Add(new { idx = i, val = kgco2.ToString("0.0") });
                }
                #endregion

                #region 존월별 
                for (int mth = 0; mth < 12; mth++)
                {
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select  Qh_outg_z,  Qh_ce_z,  Qh_d_z, Qh_s_z, Qhb_z  From HeatingSystem_Result Where 번호='" + Num + "' and 월='" + (mth + 1) + "월'");
                    if (Value.Length > 0)
                    {
                        ZoneMthData[0].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][0], 0) });
                        ZoneMthData[1].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                        ZoneMthData[2].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][2], 0) });
                        ZoneMthData[3].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][3], 0) });
                        ZoneMthData[4].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][4], 0) });
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  sum(Qh_outg_z),   sum(Qh_ce_z),   sum(Qh_d_z),  sum(Qh_s_z),  sum(Qhb_z)  From HeatingSystem_Result Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    ZoneMthData[0].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][0], 0) });
                    ZoneMthData[1].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                    ZoneMthData[2].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][2], 0) });
                    ZoneMthData[3].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][3], 0) });
                    ZoneMthData[4].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][4], 0) });
                }
                #endregion
                #region 공조존월별 
                for (int mth = 0; mth < 12; mth++)
                {
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select  Qh_outg_ahu,  Qh_ce_ahu,  Qh_d_ahu, Qh_s_ahu, Qhb_ahu  From HeatingSystem_Result Where 번호='" + Num + "' and 월='" + (mth + 1) + "월'");
                    if (Value.Length > 0)
                    {
                        ZahuMthData[0].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][0], 0) });
                        ZahuMthData[1].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                        ZahuMthData[2].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][2], 0) });
                        ZahuMthData[3].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][3], 0) });
                        ZahuMthData[4].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][4], 0) });
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  sum(Qh_outg_ahu),   sum(Qh_ce_ahu),   sum(Qh_d_ahu),  sum(Qh_s_ahu),  sum(Qhb_ahu)  From HeatingSystem_Result Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    ZahuMthData[0].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][0], 0) });
                    ZahuMthData[1].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                    ZahuMthData[2].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][2], 0) });
                    ZahuMthData[3].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][3], 0) });
                    ZahuMthData[4].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][4], 0) });
                }
                #endregion

                double[] ce_mth = new double[12], d_mth = new double[12], s_mth = new double[12], g_mth = new double[12], f_mth = new double[12];
                double ce_a = 0, d_a = 0, s_a = 0, g_a = 0, f_a = 0;
                #region 보조에너지
                for (int mth = 0; mth < 12; mth++)
                {
                    double w = 0;
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select Wh_ce, Wh_d, Wh_s, Wh_g From HeatingSystem_Result Where 번호='" + Num + "' and 월='" + (mth + 1) + "월'");
                    if (Value.Length > 0)
                    {
                        ce_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][0]); d_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][1]); s_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][2]); g_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][3]);
                        f_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][0]) + Program.UTIL.ToDoubleOrZero(Value[0][1])+ Program.UTIL.ToDoubleOrZero(Value[0][2])+ Program.UTIL.ToDoubleOrZero(Value[0][3]);

                        WMthData[1].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][0], 1) });
                        WMthData[2].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][1], 1) });
                        WMthData[3].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][2], 1) });
                        WMthData[4].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][3], 1) });
                        for(int a=0; a < Value[0].Length; a++)
                        {
                            w += Value[0][a] != "" ? Program.UTIL.ToDoubleOrZero(Value[0][a]) : 0;
                        }
                        WMthData[0].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(w.ToString(), 1) });
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  sum(Wh_ce), sum(Wh_d), sum(Wh_s), sum(Wh_g)  From HeatingSystem_Result Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    double w = 0;
                    ce_a = Program.UTIL.ToDoubleOrZero(Value[0][0]); d_a = Program.UTIL.ToDoubleOrZero(Value[0][1]); s_a = Program.UTIL.ToDoubleOrZero(Value[0][2]); g_a = Program.UTIL.ToDoubleOrZero(Value[0][3]);
                    f_a = Program.UTIL.ToDoubleOrZero(Value[0][0]) + Program.UTIL.ToDoubleOrZero(Value[0][1]) + Program.UTIL.ToDoubleOrZero(Value[0][2]) + Program.UTIL.ToDoubleOrZero(Value[0][3]);
                    WMthData[1].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][0], 1) });
                    WMthData[2].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][1], 1) });
                    WMthData[3].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][2], 1) });
                    WMthData[4].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][3], 1) });
                    for (int a = 0; a < Value[0].Length; a++)
                    {
                        w += Value[0][a] != "" ? Program.UTIL.ToDoubleOrZero(Value[0][a]) : 0;
                    }
                    WMthData[0].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(w.ToString(), 1) });
                }
                #endregion

                List<object> nd_chart = new List<object>();
                List<object> ce_chart = new List<object>();
                List<object> d_chart = new List<object>();
                List<object> s_chart = new List<object>();
                List<object> f_chart = new List<object>();
                List<object> g_chart = new List<object>();

                #region 에너지소요량 월별 
                for (int mth = 0; mth < 12; mth++)
                {
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select  Qh_f,  Qh_outg, Qh_ce, Qh_d, Qh_s, Qh_gen, Qhb_z, Qhb_ahu From HeatingSystem_Result Where 번호='" + Num + "' and 월='" + (mth + 1) + "월'");
                    if (Value.Length > 0)
                    {
                        ce_mth[mth] = ce_mth[mth] + Program.UTIL.ToDoubleOrZero(Value[0][2]); d_mth[mth] = d_mth[mth] + Program.UTIL.ToDoubleOrZero(Value[0][3]); s_mth[mth] = s_mth[mth] + Program.UTIL.ToDoubleOrZero(Value[0][4]); g_mth[mth] = g_mth[mth] + Program.UTIL.ToDoubleOrZero(Value[0][5]);
                        f_mth[mth] = Program.UTIL.ToDoubleOrZero(Value[0][0]) + f_mth[mth];
                        MthData[0].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(f_mth[mth].ToString(), 0) });
                        MthData[1].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                        MthData[2].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(ce_mth[mth].ToString(), 0) });
                        MthData[3].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(d_mth[mth].ToString(), 0) });
                        MthData[4].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(s_mth[mth].ToString(), 0) });
                        MthData[5].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(g_mth[mth].ToString(), 0) });
                        double sum = Program.UTIL.ToDoubleOrZero(Value[0][6]) + Program.UTIL.ToDoubleOrZero(Value[0][7]);
                        MthData[6].Add(new { idx = i * 13 + mth, val = Program.UTIL.doubleComa(sum.ToString(), 0) });

                        
                        nd_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(sum.ToString(), 0)));
                        ce_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(ce_mth[mth].ToString(), 0)));
                        d_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(d_mth[mth].ToString(), 0)));
                        s_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(s_mth[mth].ToString(), 0)));
                        f_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(f_mth[mth].ToString(), 0)));
                        g_chart.Add(Program.UTIL.ToDoubleOrZero(Program.UTIL.doubleComa(g_mth[mth].ToString(), 0)));
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  Sum(Qh_f), Sum(Qh_outg), sum(Qh_ce), sum(Qh_d), sum(Qh_s),sum(Qh_gen), sum(Qhb_z), sum(Qhb_ahu)  From HeatingSystem_Result Where 번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    ce_a = ce_a + Program.UTIL.ToDoubleOrZero(Value[0][2]); d_a = d_a + Program.UTIL.ToDoubleOrZero(Value[0][3]); s_a = s_a + Program.UTIL.ToDoubleOrZero(Value[0][4]); g_a = g_a + Program.UTIL.ToDoubleOrZero(Value[0][5]);
                    f_a = Program.UTIL.ToDoubleOrZero(Value[0][0]) + f_a;
                    MthData[0].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(f_a.ToString(), 0) });
                    MthData[1].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(Value[0][1], 0) });
                    MthData[2].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(ce_a.ToString(), 0) });
                    MthData[3].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(d_a.ToString(), 0) });
                    MthData[4].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(s_a.ToString(), 0) });
                    MthData[5].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(g_a.ToString(), 0) });
                    double sum = Program.UTIL.ToDoubleOrZero(Value[0][6]) + Program.UTIL.ToDoubleOrZero(Value[0][7]);
                    MthData[6].Add(new { idx = i * 13 + 12, val = Program.UTIL.doubleComa(sum.ToString(), 0) });
                }
                #endregion
                #region
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  a.펌프1제어,b.동력  From HeatingSystem_Form as a Inner Join  User_Pump as b on a.펌프1종류 =b.번호 Where a.번호='" + Num + "'");
                if(Value.Length >0)
                {
                    PumpData[0].Add(new { idx = i, val = Program.UTIL.doubleComa(Value[0][1], 1) });
                    PumpData[2].Add(new { idx = i, val = Value[0][0] });
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  a.펌프2종류,b.동력  From HeatingSystem_Form as a Inner Join  User_Pump as b on a.펌프2종류 =b.번호 Where a.번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    PumpData[1].Add(new { idx = i, val = Program.UTIL.doubleComa(Value[0][1], 1) });
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select  a.축열용량,b.동력  From HeatingSystem_Form as a Inner Join  User_Pump as b on a.축열펌프 =b.번호 Where a.번호='" + Num + "'");
                if (Value.Length > 0)
                {
                    PumpData[3].Add(new { idx = i, val = Program.UTIL.doubleComa(Value[0][0], 1) });
                    PumpData[4].Add(new { idx = i, val = Program.UTIL.doubleComa(Value[0][1], 1) });
                }
                #endregion
                if (data.Count == 0)
                {
                data.Add(new { cname = "projectnum", data = FormData[0] });
                data.Add(new { cname = "heatingnum", data = FormData[1] });
                data.Add(new { cname = "heatingnum2", data = FormData[2] });
                data.Add(new { cname = "heating_layers", data = HeatingLayersData });
                data.Add(new { cname = "heatingname", data = FormData[3] });
                data.Add(new { cname = "mainsystem", data = FormData[4] });
                data.Add(new { cname = "subsystem1", data = FormData[5] });
                data.Add(new { cname = "subsystem2", data = FormData[6] });
                data.Add(new { cname = "supplyreturntemper", data = FormData[7] });
                data.Add(new { cname = "pipelength", data = FormData[8] });
                data.Add(new { cname = "totpower", data = FormData[9] });
                data.Add(new { cname = "power", data = FormData[10] });
                data.Add(new { cname = "eta", data = FormData[11] });
                data.Add(new { cname = "systemcount", data = FormData[12] });
                data.Add(new { cname = "systemnum", data = FormData[13] });
                data.Add(new { cname = "etaunit", data = FormData[14] });
                data.Add(new { cname = "title", data = FormData[15] });


                data.Add(new { cname = "zone_count", data = ZoneData[0] });
                data.Add(new { cname = "zone_need", data = ZoneData[1] });
                data.Add(new { cname = "zone_max", data = ZoneData[2] });
                data.Add(new { cname = "zone_ce1", data = ZoneData[3] });
                data.Add(new { cname = "zone_ce2", data = ZoneData[4] });
                data.Add(new { cname = "zone_area", data = ZoneData[5] });


                data.Add(new { cname = "zahu_count", data = ZahuData[0] });
                data.Add(new { cname = "zahu_need", data = ZahuData[1] });
                data.Add(new { cname = "zahu_max", data = ZahuData[2] });
                data.Add(new { cname = "zahu_ce1", data = ZahuData[3] });
                data.Add(new { cname = "zahu_ce2", data = ZahuData[4] });
                data.Add(new { cname = "zahu_area", data = ZahuData[5] });


                data.Add(new { cname = "heatsource", data = SourceData[0] });
                data.Add(new { cname = "top_power", data = SourceData[1] });
                data.Add(new { cname = "top_in", data = SourceData[2] });
                data.Add(new { cname = "top_out", data = SourceData[3] });


                data.Add(new { cname = "annual_nd", data = AnnualData[0] });
                data.Add(new { cname = "annual_ce", data = AnnualData[1] });
                data.Add(new { cname = "annual_d", data = AnnualData[2] });
                data.Add(new { cname = "annual_s", data = AnnualData[3] });
                data.Add(new { cname = "annual_outg", data = AnnualData[4] });
                data.Add(new { cname = "annual_f", data = AnnualData[5] });
                data.Add(new { cname = "annual_w", data = AnnualData[6] });
                data.Add(new { cname = "annual_p", data = AnnualData[7] });
                data.Add(new { cname = "annual_kgco2", data = AnnualData[8] });


                data.Add(new { cname = "zone_mth_outg", data = ZoneMthData[0] });
                data.Add(new { cname = "zone_mth_ce", data = ZoneMthData[1] });
                data.Add(new { cname = "zone_mth_d", data = ZoneMthData[2] });
                data.Add(new { cname = "zone_mth_s", data = ZoneMthData[3] });
                data.Add(new { cname = "zone_mth_nd", data = ZoneMthData[4] });

                data.Add(new { cname = "zahu_mth_outg", data = ZahuMthData[0] });
                data.Add(new { cname = "zahu_mth_ce", data = ZahuMthData[1] });
                data.Add(new { cname = "zahu_mth_d", data = ZahuMthData[2] });
                data.Add(new { cname = "zahu_mth_s", data = ZahuMthData[3] });
                data.Add(new { cname = "zahu_mth_nd", data = ZahuMthData[4] });

                data.Add(new { cname = "mth_f", data = MthData[0] });
                data.Add(new { cname = "mth_outg", data = MthData[1] });
                data.Add(new { cname = "mth_ce", data = MthData[2] });
                data.Add(new { cname = "mth_d", data = MthData[3] });
                data.Add(new { cname = "mth_s", data = MthData[4] });
                data.Add(new { cname = "mth_g", data = MthData[5] });
                data.Add(new { cname = "mth_nd", data = MthData[6] });

                data.Add(new { cname = "w", data = WMthData[0] });
                data.Add(new { cname = "w_ce", data = WMthData[1] });
                data.Add(new { cname = "w_d", data = WMthData[2] });
                data.Add(new { cname = "w_s", data = WMthData[3] });
                data.Add(new { cname = "w_g", data = WMthData[4] });

                data.Add(new { cname = "pump1_power", data = PumpData[0] });
                data.Add(new { cname = "pump2_power", data = PumpData[1] });
                data.Add(new { cname = "pump_control", data = PumpData[2] });
                data.Add(new { cname = "volume_s", data = PumpData[3] });
                data.Add(new { cname = "pumps_power", data = PumpData[4] });
                }

               
                chart_nd.Add(System.Text.Json.JsonSerializer.Serialize(nd_chart.ToArray()));
                chart_ce.Add(System.Text.Json.JsonSerializer.Serialize(ce_chart.ToArray()));
                chart_d.Add(System.Text.Json.JsonSerializer.Serialize(d_chart.ToArray()));
                chart_s.Add(System.Text.Json.JsonSerializer.Serialize(s_chart.ToArray()));
                chart_g.Add(System.Text.Json.JsonSerializer.Serialize(g_chart.ToArray()));
                chart_f.Add(System.Text.Json.JsonSerializer.Serialize(f_chart.ToArray()));
                double max = 0;
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select Max(Qh_outg), Max(Qh_f) From HeatingSystem_Result Where 번호='" + Num + "' and 월='1월'");
                if (Value.Length > 0)
                {
                    max = Program.UTIL.ToDoubleOrZero(Value[0][0]) > Program.UTIL.ToDoubleOrZero(Value[0][1]) ? Program.UTIL.ToDoubleOrZero(Value[0][0]) : Program.UTIL.ToDoubleOrZero(Value[0][1]);
                }
                int n = ((int)max).ToString().Length;
                max = Program.UTIL.ToDoubleOrZero(String.Format("{0:F0}", max / Math.Pow(10, n - 1))) * Math.Pow(10, n - 1) + Math.Pow(10, n - 1);
                if (charts != "") charts += ",";
                charts += "{data:[" +
                "{type:\"bar\",barPercentage:0.4,label:\"에너지요구량 [kWh]\",data:" + chart_nd[i] + ",borderColor:\"#A9D18E\",backgroundColor:\"#A9D18E\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"공급열손실 [kWh]\",data:" + chart_ce[i] + ",borderColor:\"#70AD47\",backgroundColor:\"#70AD47\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"분배열손실 [kWh]\",data:" + chart_d[i] + ",borderColor:\"#FFD966\",backgroundColor:\"#FFD966\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"저장열손실 [kWh]\",data:" + chart_s[i] + ",borderColor:\"#9DC3E6\",backgroundColor:\"#9DC3E6\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"생산열손실 [kWh]\",data:" + chart_g[i] + ",borderColor:\"##B4A7D6\",backgroundColor:\"##B4A7D6\",dash:false}," +
                "{type:\"line\",yAxisID: 'y',label:\"에너지소요량 [kWh]\",data:" + chart_f[i] + ",borderColor:\"#ED7D31\",backgroundColor:\"#ED7D31\",dash:false, tension: 0.4}," +
                "],max:" + max.ToString() + ",step:100,legend:true,stacked:true}";

            }
            s = System.Text.Json.JsonSerializer.Serialize(items.ToArray());
            s2 = System.Text.Json.JsonSerializer.Serialize(data.ToArray());

            Debug.Print("start");

            return "init(" + s + "," + s2 + "," + "[" + charts + "])";
        }

        private List<object> BuildHeatingImageLayers(string num)
        {
            List<object> layers = new List<object>();
            string[][] form = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form",
                "복합설비유무,주요설비,보조설비1,펌프유무,공급설비1종류,공급설비2종류,축열유무,축열펌프유무",
                "번호 = '" + num + "'");
            if (form.Length == 0)
            {
                return layers;
            }

            void AddDbImage(string condition, double x, double y, double width, double height)
            {
                string[][] image = Program.DB.getValue(DB.type.BaseDB_Heating, "난방설비이미지", "이미지", condition);
                if (image.Length > 0 && !string.IsNullOrWhiteSpace(image[0][0]))
                {
                    layers.Add(new { s = image[0][0], x, y, w = width, h = height });
                }
            }

            void AddProductionAndSource(string system, double systemX, double sourceX)
            {
                if (string.IsNullOrWhiteSpace(system))
                {
                    return;
                }

                AddDbImage("항목유형 = '생산설비' And 설비유형 = '" + system + "' And 설치유형 = '신규'",
                    systemX, 77, 110, 170);
                AddDbImage("항목유형 = '열원' And 설비유형 = '" + system + "' And 설치유형 = '신규'",
                    sourceX, 87, 110, 160);
            }

            void AddSupply(string supply, double y)
            {
                if (string.IsNullOrWhiteSpace(supply))
                {
                    return;
                }

                string imageType = supply == "CAV유닛" || supply == "VAV유닛" || supply == "파워팬유닛"
                    ? "공조기" : supply;
                AddDbImage("항목유형 = '공급설비' And 설비유형 = '" + imageType + "' And 설치유형 = '신규'",
                    711, y, 182, 80);
            }

            string complex = form[0][0];
            string mainSystem = form[0][1];
            string subSystem = form[0][2];
            string pumpUse = form[0][3];
            string supply1 = form[0][4];
            string supply2 = form[0][5];
            string storageUse = form[0][6]?.Split('+')[0];
            string storagePumpUse = form[0][7];

            AddDbImage("항목유형 = '분배설비' And 설비유형 = '메인'", 0, 0, 900, 290);

            if (complex == "복합설비가동" && !string.IsNullOrWhiteSpace(subSystem))
            {
                AddDbImage("항목유형 = '분배설비' And 설비유형 = '서브'", 0, 0, 235, 290);
                AddDbImage("항목유형 = '분배설비' And 설비유형 = '서브2'", 620, 157, 53, 65);
                AddProductionAndSource(subSystem, 100, -5);
            }

            AddProductionAndSource(mainSystem, 350, 245);

            if (storageUse == "축열탱크 있음")
            {
                AddDbImage("항목유형 = '저장설비' And 설치유형 = '신규'", 490, 80, 125, 170);
            }
            if (storagePumpUse == "축열펌프 있음")
            {
                AddDbImage("항목유형 = '분배설비' And 설비유형 = '펌프'", 470, 148, 22, 38);
            }
            if (pumpUse == "펌프 있음")
            {
                AddDbImage("항목유형 = '분배설비' And 설비유형 = '펌프'", 685, 148, 22, 38);
            }

            AddSupply(supply1, 38);
            AddSupply(supply2, 118);

            return layers;
        }

        private ArrayList Split_(String nonSplit)
        {
            ArrayList split = new ArrayList();
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    split.Clear();
                    foreach (var item in token)
                    {
                        split.Add(item.ToString());
                    }
                }
                else
                {
                    split.Clear();
                    split.Add(nonSplit);
                }
            }
            return split;
        }

    }
}
