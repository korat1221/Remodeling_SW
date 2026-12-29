using main.contents.Result.Element_Report;
using main.subcontents.CoolingSystem;
using Microsoft.Web.WebView2.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace main.contents.Result.Building_Report
{
    public partial class Building_Report : Form
    {
        bool scriptable = false;
        public Building_Report()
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
                string s = args.TryGetWebMessageAsString();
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
            if (scriptable && !string.IsNullOrEmpty(script))
            {
                webView21.CoreWebView2.ExecuteScriptAsync(script);
            }
        }
        public void load_List()
        {
            List<object> MainMenu = new List<object>();

            MainMenu.Add(new { text = "전기소요량", id = "{\\\"formID\\\":52,\\\"ID\\\":\\\"Result_6\\\"}" }); // 예시 코드: 메인 메뉴 동적 할당
            string[][] Final = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "연료", "not 연료='전기'");
            if (Final.Length > 0)
            {
                MainMenu.Add(new { text = Final[0][0]+"소요량", id = "{\\\"formID\\\":68,\\\"ID\\\":\\\"Result_7\\\"}" }); // 예시 코드: 메인 메뉴 동적 할당
            }

            Program.UTIL.resetMainTree(6, 0, MainMenu.ToArray(), "56"); // 예시 코드: 메인 메뉴 동적 할당
           
        }

        public void LoadData(string ID)            // 리스트에서 항목 더블 클릭시 - 뷰를 ID 의 getValue 값으로 채우기
        {
            load_List();
            string[][] 프로젝트유형 = Program.DB.querySQL(DB.type.ProjListDB, "Select type from projects where current = '1'");
            if (프로젝트유형[0][0] == "1" || 프로젝트유형[0][0] == "4")
            {
                runScript(Report_Before());
            }
            else
            {
                runScript(Report_After());
            }
        }

        // 부문별 공간 바닥면적 (제로에너지건축물 인증기준 별표1)
        // [0]난방 [1]냉방 [2]급탕 [3]조명 [4]환기 [5]평가면적(부문 공간 바닥면적의 합집합)
        // 난방·냉방: 단열외피 안의 모든 존 (비냉난방 존 포함, ECO2의 층 단위 판정은 따르지 않음 — 사내 기준)
        // 급탕: 일일급탕요구량이 있는 존 / 조명: 조명 소요량이 있는 존 / 환기: 급기·배기량이 있는 존과 인접존 급기를 받는 존
        private double[] Calc_부문별면적(string ProjNum)
        {
            double[] 면적 = new double[6];
            string[][] 존 = Program.DB.getValue(ProjNum, "ZoneGeneral_Form", "존번호,순바닥면적,일일급탕요구량", "");
            string[][] 환기목록 = Program.DB.getValue(ProjNum, "AHUZoneVent_Form", "존,급기량,배기량,인접존,인접존배기량", "");
            string[][] 조명결과 = Program.DB.querySQL(ProjNum, "SELECT 번호, SUM(Final_kWh) FROM Zone_LightResult GROUP BY 번호");

            List<string> 환기존 = new List<string>();
            for (int v = 0; v < 환기목록.Length; v++)
            {
                if (Program.UTIL.ToDoubleOrZero(환기목록[v][1]) > 0 || Program.UTIL.ToDoubleOrZero(환기목록[v][2]) > 0)
                {
                    환기존.Add(환기목록[v][0]);
                }
                if (Program.UTIL.ToDoubleOrZero(환기목록[v][4]) > 0)
                {
                    환기존.Add(환기목록[v][3]);
                }
            }

            List<string> 조명존 = new List<string>();
            for (int l = 0; l < 조명결과.Length; l++)
            {
                if (Program.UTIL.ToDoubleOrZero(조명결과[l][1]) > 0)
                {
                    조명존.Add(조명결과[l][0]);
                }
            }

            for (int z = 0; z < 존.Length; z++)
            {
                double A = Program.UTIL.ToDoubleOrZero(존[z][1]);
                bool 급탕 = Program.UTIL.ToDoubleOrZero(존[z][2]) > 0;
                bool 조명 = 조명존.Contains(존[z][0]);
                bool 환기 = 환기존.Contains(존[z][0]);
                면적[0] += A; //난방: 모든 존
                면적[1] += A; //냉방: 모든 존
                if (급탕) { 면적[2] += A; }
                if (조명) { 면적[3] += A; }
                if (환기) { 면적[4] += A; }
                면적[5] += A; //평가면적: 난방·냉방 면적이 모든 존을 덮으므로 합집합 = 모든 존
            }
            return 면적;
        }

        // 면적이 0인 부문(설비 없음)은 0으로 표시
        private double 면적당(double 값, double 면적)
        {
            if (면적 > 0)
            {
                return 값 / 면적;
            }
            return 0;
        }

        // 1차에너지 환산계수 (건축물 에너지효율등급 인증제도 운영규정 별표3)
        private double 환산계수(string 연료)
        {
            if (연료 == "전기") { return 2.75; }
            if (연료 == "지역난방") { return 0.728; }
            if (연료 == "지역냉방") { return 0.937; }
            return 1.1;
        }

        private string 설비연료(string ProjNum, string table, string column, string 설비번호)
        {
            string[][] v = Program.DB.getValue(ProjNum, table, column, "번호='" + 설비번호 + "'");
            if (v.Length > 0)
            {
                return v[0][0];
            }
            return "";
        }

        // 신재생 1차에너지 (연간, kWh)
        // [0]전기 생산 [1]열 생산 [2]생산에 필요한 에너지(소비)
        // 열 생산은 연결된 난방·급탕·냉방 설비 연료의 환산계수 적용, 배분되지 않은 나머지는 연료 1.1
        private double[] Calc_신재생1차(string ProjNum)
        {
            double[] 결과 = new double[3];
            string[][] re = Program.DB.getValue(ProjNum, "RESystem_Result", "생산소비,생산유형,소비연료,난방설비,급탕설비,냉방설비,총에너지,난방,급탕,냉방", "");
            for (int r = 0; r < re.Length; r++)
            {
                double 총 = Program.UTIL.ToDoubleOrZero(re[r][6]);
                if (re[r][0] == "생산" && re[r][1] == "전기")
                {
                    결과[0] += 총 * 2.75;
                }
                if (re[r][0] == "생산" && re[r][1] == "열")
                {
                    double 난방 = Program.UTIL.ToDoubleOrZero(re[r][7]);
                    double 급탕 = Program.UTIL.ToDoubleOrZero(re[r][8]);
                    double 냉방 = Program.UTIL.ToDoubleOrZero(re[r][9]);
                    double 미배분 = Math.Max(0, 총 - 난방 - 급탕 - 냉방);
                    결과[1] += 난방 * 환산계수(설비연료(ProjNum, "HeatingSystem_Result", "연료", re[r][3])) + 급탕 * 환산계수(설비연료(ProjNum, "DHWSystem_Result", "연료", re[r][4])) + 냉방 * 환산계수(설비연료(ProjNum, "CoolingSystem_Result", "Fuel", re[r][5])) + 미배분 * 1.1;
                }
                if (re[r][0] == "소비")
                {
                    결과[2] += 총 * 환산계수(re[r][2]);
                }
            }
            return 결과;
        }

        // 1차에너지 총소요량 [kWh/m²·년] = 신재생 차감 전 부문별 1차 ÷ 부문면적의 합 (자립률 분모)
        // 차감 전 컬럼이 없는 프로젝트(수정 전 계산, 미재계산 비교 프로젝트)는 저장된 부문값으로 계산
        private double Calc_일차총소요량(string ProjNum, double[] 부문면적)
        {
            string[][] 컬럼 = Program.DB.querySQL(ProjNum, "PRAGMA table_info(FinalEnergy_Result)");
            bool 차감전있음 = false;
            for (int c = 0; c < 컬럼.Length; c++)
            {
                if (컬럼[c][1] == "난방_차감전") { 차감전있음 = true; }
            }
            string 전기컬럼 = 차감전있음 ? "난방_차감전,냉방_차감전,급탕_차감전,조명_차감전,공조_차감전" : "난방,냉방,급탕,조명,공조";
            double[] 부문1차 = new double[5];
            for (int mth = 0; mth < 12; mth++)
            {
                string 월 = (mth + 1).ToString() + "월";
                string[][] 전기 = Program.DB.getValue(ProjNum, "FinalEnergy_Result", 전기컬럼, "연료='전기' and 월 ='" + 월 + "'");
                string[][] 가스 = Program.DB.getValue(ProjNum, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조", "(연료='가스' OR 연료='기름') and 월 ='" + 월 + "'");
                string[][] 지역 = Program.DB.getValue(ProjNum, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조", "연료='지역난방' and 월 ='" + 월 + "'");
                for (int k = 0; k < 5; k++)
                {
                    double 전기k = 전기.Length > 0 ? Program.UTIL.ToDoubleOrZero(전기[0][k]) : 0;
                    double 가스k = 가스.Length > 0 ? Program.UTIL.ToDoubleOrZero(가스[0][k]) : 0;
                    double 지역k = 지역.Length > 0 ? Program.UTIL.ToDoubleOrZero(지역[0][k]) : 0;
                    부문1차[k] += 전기k * 2.75 + 가스k * 1.1 + 지역k * 0.728;
                }
            }
            return 면적당(부문1차[0], 부문면적[0]) + 면적당(부문1차[1], 부문면적[1]) + 면적당(부문1차[2], 부문면적[2]) + 면적당(부문1차[3], 부문면적[3]) + 면적당(부문1차[4], 부문면적[4]);
        }

        // ZEB 등급 (2026 기준: 1차에너지소요량 또는 에너지자립률)
        private string ZEB등급(string ProjNum, double 일차소요량, double 자립률)
        {
            string[][] 용도 = Program.DB.getValue(ProjNum, "BuildingGeneral", "건물용도", "");
            double[] 소요기준 = new double[] { -70, -30, 10, 50, 90, 130 };
            if (용도.Length > 0 && (용도[0][0] == "단독주택" || 용도[0][0] == "공동주택"))
            {
                소요기준 = new double[] { -10, 10, 30, 50, 70, 90 };
            }
            double[] 자립기준 = new double[] { 1.2, 1.0, 0.8, 0.6, 0.4, 0.2 };
            string[] 등급명 = new string[] { "ZEB Plus", "ZEB 1등급", "ZEB 2등급", "ZEB 3등급", "ZEB 4등급", "ZEB 5등급" };
            for (int g = 0; g < 6; g++)
            {
                if (일차소요량 < 소요기준[g] || 자립률 >= 자립기준[g])
                {
                    return 등급명[g];
                }
            }
            return "None";
        }

        // 합이 0이면 비율은 "-"
        private string 비율(double 값, double 합)
        {
            if (합 > 0)
            {
                return (값 / 합 * 100).ToString("0.0");
            }
            return "-";
        }

        // 에너지요구량 상세 · 에너지소요량 상세 페이지 (건물 레포트 뒤에 이어서 출력)
        // items, data에 두 페이지와 칸 값을 추가하고, 두 페이지의 차트 3개를 문자열로 반환
        private string Report_EnergyDetail(List<object> items, List<object> data)
        {
            string[][] 번호 = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");
            double[] 부문면적 = Calc_부문별면적(번호[0][0]);
            double[] 신재생1차 = Calc_신재생1차(번호[0][0]);

            List<object>[] __data = new List<object>[23];
            for (int k = 0; k < 23; k++)
            {
                __data[k] = new List<object>();
            }

            items.Add("EnergyDetail_Need.html");
            items.Add("EnergyDetail_Use.html");

            #region 열전달계수
            // [0]외벽(지중벽 포함) [1]지붕 [2]최하층바닥 [3]창호 [4]커튼월창 [5]외부출입문 [6]2D 열교 [7]내벽 [8]층간슬래브 [9]기계환기 [10]자연환기 [11]침기
            // 기계환기는 열회수 반영 전 값 = 0.34 × nmech × 체적(순바닥면적 × 천장고), 인접존 환기(HV_z) 포함
            // 냉난방 존만 집계: 비냉난방 존의 외피는 인접 냉난방 존의 내벽·층간슬래브(식 111, 직렬 경로 H)에 이미 들어 있어 함께 더하면 중복
            double[] 열전달계수 = new double[12];
            string[][] 존정보 = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호,순바닥면적,천장고,냉난방유무", "");
            string[][] 존H = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "존번호,HT_Win,HT_CW,HT_Wall,HT_GWall,HT_Door,HT_InWall,HT_TB_tot,HT_Roof,HT_Floor,HT_Slab,nmech,HV_z,HV_win,HV_inf", "난방_냉방='난방' and 월='1월'");
            for (int z = 0; z < 존H.Length; z++)
            {
                double 체적 = 0;
                string 냉난방유무 = "";
                for (int k = 0; k < 존정보.Length; k++)
                {
                    if (존정보[k][0] == 존H[z][0])
                    {
                        체적 = Program.UTIL.ToDoubleOrZero(존정보[k][1]) * Program.UTIL.ToDoubleOrZero(존정보[k][2]);
                        냉난방유무 = 존정보[k][3];
                    }
                }
                if (냉난방유무 != "비냉난방")
                {
                    열전달계수[0] += Program.UTIL.ToDoubleOrZero(존H[z][3]) + Program.UTIL.ToDoubleOrZero(존H[z][4]); //외벽 + 지중벽
                    열전달계수[1] += Program.UTIL.ToDoubleOrZero(존H[z][8]); //지붕
                    열전달계수[2] += Program.UTIL.ToDoubleOrZero(존H[z][9]); //최하층바닥
                    열전달계수[3] += Program.UTIL.ToDoubleOrZero(존H[z][1]); //창호
                    열전달계수[4] += Program.UTIL.ToDoubleOrZero(존H[z][2]); //커튼월창
                    열전달계수[5] += Program.UTIL.ToDoubleOrZero(존H[z][5]); //외부출입문
                    열전달계수[6] += Program.UTIL.ToDoubleOrZero(존H[z][7]); //2D 열교
                    열전달계수[7] += Program.UTIL.ToDoubleOrZero(존H[z][6]); //내벽
                    열전달계수[8] += Program.UTIL.ToDoubleOrZero(존H[z][10]); //층간슬래브
                    열전달계수[9] += 0.34 * Program.UTIL.ToDoubleOrZero(존H[z][11]) * 체적 + Program.UTIL.ToDoubleOrZero(존H[z][12]); //기계환기(열회수 반영 전) + 인접존 환기
                    열전달계수[10] += Program.UTIL.ToDoubleOrZero(존H[z][13]); //자연환기
                    열전달계수[11] += Program.UTIL.ToDoubleOrZero(존H[z][14]); //침기
                }
            }
            double 열전달계수합 = 0;
            for (int k = 0; k < 12; k++)
            {
                열전달계수합 += 열전달계수[k];
            }
            for (int k = 0; k < 12; k++)
            {
                __data[0].Add(new { idx = k, val = 열전달계수[k].ToString("0.0") }); //열전달계수
                __data[1].Add(new { idx = k, val = 비율(열전달계수[k], 열전달계수합) }); //열전달계수 비율
            }
            __data[0].Add(new { idx = 12, val = 열전달계수합.ToString("0.0") }); //열전달계수 합계
            __data[1].Add(new { idx = 12, val = "100.0" }); //열전달계수 비율 합계
            data.Add(new { cname = "ht_val", data = __data[0] });
            data.Add(new { cname = "ht_pct", data = __data[1] });
            #endregion

            #region 항목별 에너지요구량
            // 월별 방법: 난방 Qb = Qsink − η·Qsource, 냉방 Qb = Qsource − η·Qsink
            // 항목은 DB 원값(η 미반영)으로 집계하고, η로 빠지는 몫은 축열 행(이용계수)으로 난방은 손실 묶음, 냉방은 획득 묶음에 넣음
            // 난방: 손실 + 이용계수 = 획득 + 요구량, 이용계수 = (1 − η)·(획득 − 복사열손실)
            // 냉방: 획득 + 이용계수 = 손실 + 요구량, 이용계수 = (1 − η)·(관류 + 환기)
            // Qb > 0인 존·월만 집계, 잠열도 같은 존·월만 (난방 행 가습, 냉방 행 제습 — 냉방은 냉방 설비 존 요구량과 같은 값)
            // [0~8]관류 [9~11]환기 [12]복사 → 손실, [13~15]일사 [16]내부발열 → 획득
            // 인접 비냉난방 존에서 넘어온 일사는 성분별(_ztu)로 창호 일사·커튼월창 일사·불투명 일사·복사열손실에 더함 (합계는 QStr_tot 기준과 같음)
            string[] 항목명 = { "창호", "커튼월창", "외벽", "외부출입문", "내벽", "2D 열교", "지붕", "최하층바닥", "층간슬래브", "기계환기", "자연환기", "침기", "복사열손실", "창호 일사", "커튼월창 일사", "불투명 일사", "내부발열" };
            double[] 난방항목 = new double[17], 냉방항목 = new double[17];
            double 난방요구량 = 0, 냉방요구량 = 0, 가습요구량 = 0, 제습요구량 = 0, 난방이용계수 = 0, 냉방이용계수 = 0;
            string[][] 존Q = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "난방_냉방,Qb_mth,eta,QTsink_Win,QTsink_CW,QTsink_Wall,QTsink_GWall,QTsink_Door,QTsink_Inwall,QTsink_TB,QTsink_Roof,QTsink_Floor,QTsink_Slab,QV_mech_sink,QV_z_sink,QV_win_sink,QV_inf_sink,QS_rad_tot,QS_rad_ztu,QStr_Win,QStr_Win_ztu,QStr_CW,QStr_CW_ztu,QSopsource_tot,QSopsource_ztu,QI_tot,Q_DHU_tot,Q_HU_tot", "");
            for (int r = 0; r < 존Q.Length; r++)
            {
                double Qb = Program.UTIL.ToDoubleOrZero(존Q[r][1]);
                double eta = Program.UTIL.ToDoubleOrZero(존Q[r][2]);
                double[] 항목 = new double[17];
                항목[0] = Program.UTIL.ToDoubleOrZero(존Q[r][3]); //창호
                항목[1] = Program.UTIL.ToDoubleOrZero(존Q[r][4]); //커튼월창
                항목[2] = Program.UTIL.ToDoubleOrZero(존Q[r][5]) + Program.UTIL.ToDoubleOrZero(존Q[r][6]); //외벽 + 지중벽
                항목[3] = Program.UTIL.ToDoubleOrZero(존Q[r][7]); //외부출입문
                항목[4] = Program.UTIL.ToDoubleOrZero(존Q[r][8]); //내벽
                항목[5] = Program.UTIL.ToDoubleOrZero(존Q[r][9]); //2D 열교
                항목[6] = Program.UTIL.ToDoubleOrZero(존Q[r][10]); //지붕
                항목[7] = Program.UTIL.ToDoubleOrZero(존Q[r][11]); //최하층바닥
                항목[8] = Program.UTIL.ToDoubleOrZero(존Q[r][12]); //층간슬래브
                항목[9] = Program.UTIL.ToDoubleOrZero(존Q[r][13]) + Program.UTIL.ToDoubleOrZero(존Q[r][14]); //기계환기 + 인접존 환기
                항목[10] = Program.UTIL.ToDoubleOrZero(존Q[r][15]); //자연환기
                항목[11] = Program.UTIL.ToDoubleOrZero(존Q[r][16]); //침기
                항목[12] = Program.UTIL.ToDoubleOrZero(존Q[r][17]) + Program.UTIL.ToDoubleOrZero(존Q[r][18]); //복사열손실 + 인접 비냉난방 존 몫
                항목[13] = Program.UTIL.ToDoubleOrZero(존Q[r][19]) + Program.UTIL.ToDoubleOrZero(존Q[r][20]); //창호 일사 + 인접 비냉난방 존 몫
                항목[14] = Program.UTIL.ToDoubleOrZero(존Q[r][21]) + Program.UTIL.ToDoubleOrZero(존Q[r][22]); //커튼월창 일사 + 인접 비냉난방 존 몫
                항목[15] = Program.UTIL.ToDoubleOrZero(존Q[r][23]) + Program.UTIL.ToDoubleOrZero(존Q[r][24]); //불투명 일사 + 인접 비냉난방 존 몫
                항목[16] = Program.UTIL.ToDoubleOrZero(존Q[r][25]); //내부발열
                if (Qb > 0 && 존Q[r][0] == "난방")
                {
                    난방요구량 += Qb;
                    가습요구량 += Program.UTIL.ToDoubleOrZero(존Q[r][27]);
                    난방이용계수 += (1 - eta) * (항목[13] + 항목[14] + 항목[15] + 항목[16] - 항목[12]); //(1 − η)·(획득 − 복사열손실)
                    for (int k = 0; k < 17; k++)
                    {
                        난방항목[k] += 항목[k];
                    }
                }
                if (Qb > 0 && 존Q[r][0] == "냉방")
                {
                    냉방요구량 += Qb;
                    제습요구량 += Program.UTIL.ToDoubleOrZero(존Q[r][26]);
                    double 관류환기 = 0;
                    for (int k = 0; k < 17; k++)
                    {
                        냉방항목[k] += 항목[k];
                        관류환기 += k < 12 ? 항목[k] : 0;
                    }
                    냉방이용계수 += (1 - eta) * 관류환기; //(1 − η)·(관류 + 환기)
                }
            }

            double 난방손실 = 0, 냉방손실 = 0, 난방획득 = 0, 냉방획득 = 0;
            for (int k = 0; k < 13; k++)
            {
                난방손실 += 난방항목[k];
                냉방손실 += 냉방항목[k];
            }
            for (int k = 13; k < 17; k++)
            {
                난방획득 += 난방항목[k];
                냉방획득 += 냉방항목[k];
            }
            난방손실 += 난방이용계수; //난방 손실 묶음에 축열 포함
            냉방획득 += 냉방이용계수; //냉방 획득 묶음에 축열 포함

            // 묶음(관류·환기·복사·일사·내부발열) 안에서 난방 + 냉방 합이 큰 순으로 정렬, 색은 묶음 안 순위별로 진한 색부터
            int[] 순서 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
            int[] 묶음시작 = { 0, 9, 12, 13, 16, 17 };
            for (int g = 0; g < 5; g++)
            {
                for (int a = 묶음시작[g]; a < 묶음시작[g + 1]; a++)
                {
                    for (int b = a + 1; b < 묶음시작[g + 1]; b++)
                    {
                        if (난방항목[순서[b]] + 냉방항목[순서[b]] > 난방항목[순서[a]] + 냉방항목[순서[a]])
                        {
                            int 앞 = 순서[a];
                            순서[a] = 순서[b];
                            순서[b] = 앞;
                        }
                    }
                }
            }
            string[] 색 = { "#0E2841", "#1F4E79", "#2E75B6", "#5B9BD5", "#9DC3E6", "#BDD7EE", "#DEEBF7", "#D6DCE4", "#EDF1F6", "#385723", "#70AD47", "#C5E0B4", "#8497B0", "#C55A11", "#F4B183", "#FBE5D6", "#FFD966" };

            // 비율: 손실 항목은 손실 합계 대비, 획득 항목은 획득 합계 대비 (난방·냉방 각각)
            // 표 행: [0~12]손실 항목 [13]축열(난방) [14~17]획득 항목 [18]축열(냉방)
            for (int p = 0; p < 17; p++)
            {
                int k = 순서[p];
                int 행 = p < 13 ? p : p + 1;
                __data[2].Add(new { idx = 행, val = "<span style='color:" + 색[p] + "'>■</span> " + 항목명[k] }); //항목
                __data[3].Add(new { idx = 행, val = 난방항목[k].ToString("#,##0") }); //난방
                __data[4].Add(new { idx = 행, val = p < 13 ? 비율(난방항목[k], 난방손실) : 비율(난방항목[k], 난방획득) }); //난방 비율
                __data[5].Add(new { idx = 행, val = 냉방항목[k].ToString("#,##0") }); //냉방
                __data[6].Add(new { idx = 행, val = p < 13 ? 비율(냉방항목[k], 냉방손실) : 비율(냉방항목[k], 냉방획득) }); //냉방 비율
            }
            __data[2].Add(new { idx = 13, val = "<span style='color:#D9D9D9'>■</span> 이용계수(축열)" });
            __data[3].Add(new { idx = 13, val = 난방이용계수.ToString("#,##0") }); //난방 축열
            __data[4].Add(new { idx = 13, val = 비율(난방이용계수, 난방손실) });
            __data[5].Add(new { idx = 13, val = "-" });
            __data[6].Add(new { idx = 13, val = "-" });
            __data[2].Add(new { idx = 18, val = "<span style='color:#D9D9D9'>■</span> 이용계수(축열)" });
            __data[3].Add(new { idx = 18, val = "-" });
            __data[4].Add(new { idx = 18, val = "-" });
            __data[5].Add(new { idx = 18, val = 냉방이용계수.ToString("#,##0") }); //냉방 축열
            __data[6].Add(new { idx = 18, val = 비율(냉방이용계수, 냉방획득) });

            // 소계: [0]관류 [1]환기 [2]일사 (항목이 하나인 복사·내부발열은 소계 없음)
            int[] 소계묶음 = { 0, 1, 3 };
            for (int s = 0; s < 3; s++)
            {
                double 난방소계 = 0, 냉방소계 = 0;
                for (int k = 묶음시작[소계묶음[s]]; k < 묶음시작[소계묶음[s] + 1]; k++)
                {
                    난방소계 += 난방항목[k];
                    냉방소계 += 냉방항목[k];
                }
                __data[7].Add(new { idx = s, val = 난방소계.ToString("#,##0") }); //난방 소계
                __data[8].Add(new { idx = s, val = s < 2 ? 비율(난방소계, 난방손실) : 비율(난방소계, 난방획득) }); //난방 소계 비율
                __data[9].Add(new { idx = s, val = 냉방소계.ToString("#,##0") }); //냉방 소계
                __data[10].Add(new { idx = s, val = s < 2 ? 비율(냉방소계, 냉방손실) : 비율(냉방소계, 냉방획득) }); //냉방 소계 비율
            }

            __data[11].Add(new { idx = 0, val = 난방손실.ToString("#,##0") }); //난방 손실 합계
            __data[11].Add(new { idx = 1, val = 난방획득.ToString("#,##0") }); //난방 획득 합계
            __data[12].Add(new { idx = 0, val = "100.0" });
            __data[12].Add(new { idx = 1, val = "100.0" });
            __data[13].Add(new { idx = 0, val = 냉방손실.ToString("#,##0") }); //냉방 손실 합계
            __data[13].Add(new { idx = 1, val = 냉방획득.ToString("#,##0") }); //냉방 획득 합계
            __data[14].Add(new { idx = 0, val = "100.0" });
            __data[14].Add(new { idx = 1, val = "100.0" });

            // 에너지요구량 [0]현열 [1]잠열(난방 가습, 냉방 제습) [2]합계, 비율은 합계 대비
            double 난방합계 = 난방요구량 + 가습요구량, 냉방합계 = 냉방요구량 + 제습요구량;
            __data[15].Add(new { idx = 0, val = 난방요구량.ToString("#,##0") }); //난방 에너지요구량(현열)
            __data[15].Add(new { idx = 1, val = 가습요구량.ToString("#,##0") }); //난방 에너지요구량(잠열) = 가습
            __data[15].Add(new { idx = 2, val = 난방합계.ToString("#,##0") }); //난방 에너지요구량 합계
            __data[21].Add(new { idx = 0, val = 비율(난방요구량, 난방합계) });
            __data[21].Add(new { idx = 1, val = 비율(가습요구량, 난방합계) });
            __data[21].Add(new { idx = 2, val = "100.0" });
            __data[16].Add(new { idx = 0, val = 냉방요구량.ToString("#,##0") }); //냉방 에너지요구량(현열)
            __data[16].Add(new { idx = 1, val = 제습요구량.ToString("#,##0") }); //냉방 에너지요구량(잠열) = 제습
            __data[16].Add(new { idx = 2, val = 냉방합계.ToString("#,##0") }); //냉방 에너지요구량 합계
            __data[22].Add(new { idx = 0, val = 비율(냉방요구량, 냉방합계) });
            __data[22].Add(new { idx = 1, val = 비율(제습요구량, 냉방합계) });
            __data[22].Add(new { idx = 2, val = "100.0" });

            data.Add(new { cname = "nd_item", data = __data[2] });
            data.Add(new { cname = "nd_h", data = __data[3] });
            data.Add(new { cname = "nd_hp", data = __data[4] });
            data.Add(new { cname = "nd_c", data = __data[5] });
            data.Add(new { cname = "nd_cp", data = __data[6] });
            data.Add(new { cname = "nd_sub_h", data = __data[7] });
            data.Add(new { cname = "nd_sub_hp", data = __data[8] });
            data.Add(new { cname = "nd_sub_c", data = __data[9] });
            data.Add(new { cname = "nd_sub_cp", data = __data[10] });
            data.Add(new { cname = "nd_tot_h", data = __data[11] });
            data.Add(new { cname = "nd_tot_hp", data = __data[12] });
            data.Add(new { cname = "nd_tot_c", data = __data[13] });
            data.Add(new { cname = "nd_tot_cp", data = __data[14] });
            data.Add(new { cname = "nd_res_h", data = __data[15] });
            data.Add(new { cname = "nd_res_c", data = __data[16] });
            data.Add(new { cname = "nd_res_hp", data = __data[21] });
            data.Add(new { cname = "nd_res_cp", data = __data[22] });

            // 에너지요구량 구성 차트(세로 누적 막대): 막대 [0]난방 손실 [1]난방 획득 [2]냉방 획득 [3]냉방 손실(난방·냉방 사이 경계선 div), 요구량(점선)은 난방 획득·냉방 손실에, 축열(연회색)은 그 반대편 묶음 맨 위에 쌓음
            string 차트1 = "{balance:{horizontal:false,legend:true,thickness:140,div:[1],tt:[" + Math.Round(난방손실).ToString("0") + "," + Math.Round(난방획득 + 난방요구량).ToString("0") + "," + Math.Round(냉방획득).ToString("0") + "," + Math.Round(냉방손실 + 냉방요구량).ToString("0") + "],labels:[[\"난방\",\"손실\"],[\"난방\",\"획득\"],[\"냉방\",\"획득\"],[\"냉방\",\"손실\"]],sets:[";
            for (int p = 0; p < 17; p++)
            {
                int k = 순서[p];
                string 난방값 = Math.Round(난방항목[k]).ToString("0");
                string 냉방값 = Math.Round(냉방항목[k]).ToString("0");
                string 막대값 = p < 13 ? 난방값 + ",0,0," + 냉방값 : "0," + 난방값 + "," + 냉방값 + ",0";
                if (난방항목[k] + 냉방항목[k] > 0) //값이 없는 항목(커튼월창·외부출입문 등)은 범례에서도 빠지도록 차트에 넣지 않음
                {
                    차트1 += "{label:\"" + 항목명[k] + "\",color:\"" + 색[p] + "\",data:[" + 막대값 + "]},";
                }
            }
            차트1 += "{label:\"축열\",short:\"축열\",color:\"#D9D9D9\",data:[" + Math.Round(난방이용계수).ToString("0") + ",0," + Math.Round(냉방이용계수).ToString("0") + ",0]},";
            차트1 += "{label:\"에너지요구량\",short:\"요구량\",color:\"#C00000\",dash:true,data:[0," + Math.Round(난방요구량).ToString("0") + ",0," + Math.Round(냉방요구량).ToString("0") + "]}]}}";
            #endregion

            #region 용도별 에너지소요량
            // 부문 [0]난방 [1]냉방 [2]급탕 [3]조명 [4]공조
            // 공조기 보조에너지는 난방·냉방 행에 같은 값이 중복 저장되어 있어 난방 행만 합산(최종에너지 공조 소요량과 같은 값)
            string[][] 난방설비 = Program.DB.querySQL(DB.type.ProjDB, "select total(Qhb_z),total(Qhb_ahu),total(Qh_ce),total(Qh_d),total(Qh_s),total(Qh_gen),total(Qh_outg),total(Qh_sol),total(Qh_f),total(Wh_ce)+total(Wh_d)+total(Wh_s)+total(Wh_g) from HeatingSystem_Result");
            string[][] 냉방설비 = Program.DB.querySQL(DB.type.ProjDB, "select total(QC_nd_z),total(QC_nd_ahu),total(QC_ce),total(QC_d),total(QC_s),total(QC_out),total(QC_f),total(W) from CoolingSystem_Result");
            string[][] 급탕설비 = Program.DB.querySQL(DB.type.ProjDB, "select total(Qwb_mth_sum),total(Qw_d),total(Qw_s),total(Qw_gen),total(Qw_outg),total(Qw_sol),total(Qw_f),total(Ww_d)+total(Ww_s)+total(Ww_g) from DHWSystem_Result");
            string[][] 조명설비 = Program.DB.querySQL(DB.type.ProjDB, "select total(Final_kWh) from Zone_LightResult");
            string[][] 공조설비 = Program.DB.querySQL(DB.type.ProjDB, "select total(급기팬보조에너지)+total(배기팬보조에너지)+total(가습보조에너지)+total(프리히팅보조에너지)+total(제어보조에너지)+total(로터모터보조에너지) from AHUSystem_Result where 난방_냉방='난방'");
            double[] 난방 = new double[10], 냉방 = new double[8], 급탕 = new double[8];
            for (int k = 0; k < 10; k++)
            {
                난방[k] = Program.UTIL.ToDoubleOrZero(난방설비[0][k]);
            }
            for (int k = 0; k < 8; k++)
            {
                냉방[k] = Program.UTIL.ToDoubleOrZero(냉방설비[0][k]);
                급탕[k] = Program.UTIL.ToDoubleOrZero(급탕설비[0][k]);
            }
            double 조명 = Program.UTIL.ToDoubleOrZero(조명설비[0][0]);
            double 공조보조 = Program.UTIL.ToDoubleOrZero(공조설비[0][0]);

            // 전기는 신재생 차감 전 값, 전기 외 연료는 첫 번째 연료 하나
            // 차감 전 컬럼이 없거나(수정 전 계산) 비어 있으면(신재생이 없어 차감 단계를 거치지 않은 프로젝트) 저장된 부문값 사용
            string[][] 컬럼 = Program.DB.querySQL(DB.type.ProjDB, "PRAGMA table_info(FinalEnergy_Result)");
            bool 차감전있음 = false;
            for (int c = 0; c < 컬럼.Length; c++)
            {
                if (컬럼[c][1] == "난방_차감전") { 차감전있음 = true; }
            }
            string 전기컬럼 = 차감전있음 ? "total(ifnull(난방_차감전,난방)),total(ifnull(냉방_차감전,냉방)),total(ifnull(급탕_차감전,급탕)),total(ifnull(조명_차감전,조명)),total(ifnull(공조_차감전,공조))" : "total(난방),total(냉방),total(급탕),total(조명),total(공조)";
            string[][] 전기 = Program.DB.querySQL(DB.type.ProjDB, "select " + 전기컬럼 + " from FinalEnergy_Result where 연료='전기' and 월 != '연간'");
            string[][] 연료 = Program.DB.querySQL(DB.type.ProjDB, "select 연료,total(난방),total(냉방),total(급탕),total(조명),total(공조) from FinalEnergy_Result where 월 != '연간' and 연료 not in ('전기','전체','') group by 연료");
            double[] 전기소요량 = new double[5], 연료소요량 = new double[5], 일차소요량 = new double[5];
            for (int k = 0; k < 5; k++)
            {
                전기소요량[k] = Program.UTIL.ToDoubleOrZero(전기[0][k]);
                연료소요량[k] = 연료.Length > 0 ? Program.UTIL.ToDoubleOrZero(연료[0][k + 1]) : 0;
                일차소요량[k] = 전기소요량[k] * 환산계수("전기") + 연료소요량[k] * 환산계수(연료.Length > 0 ? 연료[0][0] : "");
            }

            // 행별 부문 값과 해당 여부("1" 해당, "0"은 "-" 표시)
            // 에너지 수요 = 요구량 + 열손실 + 보조에너지, 에너지 공급 = 신재생 열 + 재생에너지 + 설비 소요량 + 보조에너지 (보조에너지는 양쪽에 같은 값을 넣어 수지를 맞춤)
            string[] 행이름 = { "need_z", "need_ahu", "need_ce", "need_d", "need_s", "need_gen", "need_aux", "need_tot", "in_re", "in_env", "in_f", "in_aux", "in_tot", "use_el", "use_fuel", "use_sum", "use_pri" };
            string[] 해당 = { "11110", "11000", "11000", "11100", "11100", "10100", "11101", "11111", "10100", "11100", "11110", "11101", "11111", "11111", 연료.Length > 0 ? "11111" : "00000", "11111", "11111" };
            double[][] 부문값 = new double[17][];
            부문값[0] = new double[] { 난방[0], 냉방[0], 급탕[0], 조명, 0 }; //존 에너지요구량(조명은 조명 에너지소요량)
            부문값[1] = new double[] { 난방[1], 냉방[1], 0, 0, 0 }; //공조 에너지요구량
            부문값[2] = new double[] { 난방[2], 냉방[2], 0, 0, 0 }; //공급 열손실
            부문값[3] = new double[] { 난방[3], 냉방[3], 급탕[1], 0, 0 }; //분배 열손실
            부문값[4] = new double[] { 난방[4], 냉방[4], 급탕[2], 0, 0 }; //저장 열손실
            부문값[5] = new double[] { 난방[5], 0, 급탕[3], 0, 0 }; //생산 열손실
            부문값[6] = new double[] { 난방[9], 냉방[7], 급탕[7], 0, 공조보조 }; //보조에너지(수요)
            부문값[7] = new double[] { 난방[6] + 난방[9], 냉방[5] + 냉방[7], 급탕[4] + 급탕[7], 조명, 공조보조 }; //에너지 수요 합계 = 설비 출력 + 보조에너지
            부문값[8] = new double[] { 난방[7], 0, 급탕[5], 0, 0 }; //에너지생산량(신재생 열)
            부문값[9] = new double[] { Math.Max(0, 난방[6] - 난방[7] - 난방[8]), Math.Max(0, 냉방[5] - 냉방[6]), Math.Max(0, 급탕[4] - 급탕[5] - 급탕[6]), 0, 0 }; //재생에너지(환경열) = 출력 − 신재생 열 − 설비 소요량 (냉방은 신재생 열 없음, QC_f = QC_out ÷ SEER)
            부문값[10] = new double[] { 난방[8], 냉방[6], 급탕[6], 조명, 0 }; //에너지소요량(설비)
            부문값[11] = 부문값[6]; //보조에너지(공급)
            부문값[12] = new double[5]; //에너지 공급 합계
            for (int k = 0; k < 5; k++)
            {
                부문값[12][k] = 부문값[8][k] + 부문값[9][k] + 부문값[10][k] + 부문값[11][k];
            }
            부문값[13] = 전기소요량; //전기 에너지소요량
            부문값[14] = 연료소요량; //전기 외 연료 에너지소요량
            부문값[15] = new double[5]; //에너지소요량 합계 = 전기 + 전기 외 연료
            for (int k = 0; k < 5; k++)
            {
                부문값[15][k] = 전기소요량[k] + 연료소요량[k];
            }
            부문값[16] = 일차소요량; //1차 에너지소요량
            for (int r = 0; r < 17; r++)
            {
                List<object> 칸 = new List<object>();
                double 합계 = 0;
                for (int k = 0; k < 5; k++)
                {
                    if (해당[r][k] == '1')
                    {
                        칸.Add(new { idx = k, val = 부문값[r][k].ToString("#,##0") });
                        합계 += 부문값[r][k];
                    }
                    else
                    {
                        칸.Add(new { idx = k, val = "-" });
                    }
                }
                칸.Add(new { idx = 5, val = 해당[r] == "00000" ? "-" : 합계.ToString("#,##0") });
                data.Add(new { cname = 행이름[r], data = 칸 });
            }
            __data[17].Add(new { idx = 0, val = 연료.Length > 0 ? 연료[0][0] : "가스" }); //전기 외 연료 이름
            data.Add(new { cname = "use_fuel_name", data = __data[17] });

            // 단위면적당 1차 에너지소요량 = 부문 1차 소요량 ÷ 부문면적, 합계는 부문별 값의 합
            double[] 단위면적당 = new double[5];
            double 단위면적당합 = 0;
            for (int k = 0; k < 5; k++)
            {
                단위면적당[k] = 면적당(일차소요량[k], 부문면적[k]);
                단위면적당합 += 단위면적당[k];
            }
            for (int k = 0; k < 5; k++)
            {
                __data[18].Add(new { idx = k, val = 부문면적[k].ToString("0.00") }); //적용면적
                __data[19].Add(new { idx = k, val = 단위면적당[k].ToString("0.0") }); //단위면적당 1차 에너지소요량
                __data[20].Add(new { idx = k, val = 비율(단위면적당[k], 단위면적당합) }); //용도별 비율
            }
            __data[18].Add(new { idx = 5, val = "-" });
            __data[19].Add(new { idx = 5, val = 단위면적당합.ToString("0.0") });
            __data[20].Add(new { idx = 5, val = "100.0" });
            data.Add(new { cname = "use_area", data = __data[18] });
            data.Add(new { cname = "use_pri_area", data = __data[19] });
            data.Add(new { cname = "use_ratio", data = __data[20] });

            // 수요·공급 차트(세로 누적 막대): 막대 [0]난방 수요 [1]난방 공급 [2]냉방 수요 [3]냉방 공급 [4]급탕 수요 [5]급탕 공급 [6]조명 수요 [7]조명 공급 [8]공조 수요 [9]공조 공급
            // 수요 단계(행 0~6)는 수요 막대에, 공급 단계(행 8~11)는 공급 막대에 쌓음, 실제 투입하는 에너지(설비 소요량·보조에너지)는 점선·반투명(dash)으로 강조
            string[] 단계명 = { "존 에너지요구량", "공조 에너지요구량", "공급 열손실", "분배 열손실", "저장 열손실", "생산 열손실", "보조에너지", "", "에너지생산량(신재생 열)", "재생에너지", "에너지소요량(설비)", "보조에너지" };
            string[] 단계약칭 = { "존 요구량", "공조 요구량", "공급", "분배", "저장", "생산", "보조", "", "신재생 열", "재생에너지", "설비", "보조" };
            string[] 단계색 = { "#F4B183", "#F8CBAD", "#C55A11", "#843C0C", "#BF9000", "#7F7F7F", "#7030A0", "", "#FFC000", "#C5E0B4", "#2E75B6", "#7030A0" };
            int[] 수요막대 = { 0, 2, 4, 6, 8 };
            int[] 공급막대 = { 1, 3, 5, 7, 9 };
            double[] 막대합 = new double[10];
            string 차트2 = "{balance:{horizontal:false,legend:false,thickness:70,labels:[[\"난방\",\"수요\"],[\"난방\",\"공급\"],[\"냉방\",\"수요\"],[\"냉방\",\"공급\"],[\"급탕\",\"수요\"],[\"급탕\",\"공급\"],[\"조명\",\"수요\"],[\"조명\",\"공급\"],[\"공조\",\"수요\"],[\"공조\",\"공급\"]],sets:[";
            for (int r = 0; r < 12; r++)
            {
                if (r != 7)
                {
                    double[] 막대 = new double[10];
                    for (int k = 0; k < 5; k++)
                    {
                        막대[r < 7 ? 수요막대[k] : 공급막대[k]] = 부문값[r][k];
                    }
                    string 막대값 = Math.Round(막대[0]).ToString("0");
                    for (int b = 1; b < 10; b++)
                    {
                        막대값 += "," + Math.Round(막대[b]).ToString("0");
                    }
                    for (int b = 0; b < 10; b++)
                    {
                        막대합[b] += 막대[b];
                    }
                    string 약칭 = r == 10 ? "[\"\",\"난방설비\",\"\",\"냉방설비\",\"\",\"급탕설비\",\"\",\"조명설비\",\"\",\"공조설비\"]" : "\"" + 단계약칭[r] + "\""; //설비는 막대별로 용도명을 붙임
                    string 점선 = r == 10 || r == 11 ? ",dash:true" : "";
                    차트2 += "{label:\"" + 단계명[r] + "\",short:" + 약칭 + ",color:\"" + 단계색[r] + "\"" + 점선 + ",data:[" + 막대값 + "]},";
                }
            }
            string 막대합계 = Math.Round(막대합[0]).ToString("0");
            for (int b = 1; b < 10; b++)
            {
                막대합계 += "," + Math.Round(막대합[b]).ToString("0");
            }
            차트2 += "],tt:[" + 막대합계 + "],div:[1,3,5,7]}}"; //div: 용도 경계선을 그을 막대 번호(난방|냉방|급탕|조명|공조)

            // 1차 에너지소요량 · 신재생 에너지생산량 차트(가로 누적 막대) [kWh/m²·년]: 생산량은 평가면적 기준
            string[] 부문명 = { "난방", "냉방", "급탕", "조명", "공조" };
            string[] 부문색 = { "#F4B183", "#9DC3E6", "#A9D18E", "#FFD966", "#70AD47" };
            double 전기생산 = 면적당(신재생1차[0], 부문면적[5]);
            double 열생산 = 면적당(신재생1차[1], 부문면적[5]);
            string 차트3 = "{balance:{horizontal:true,legend:false,labels:[\"소요량 " + 단위면적당합.ToString("0.0") + "\",\"생산량 " + (전기생산 + 열생산).ToString("0.0") + "\"],sets:[";
            for (int k = 0; k < 5; k++)
            {
                차트3 += "{label:\"" + 부문명[k] + "\",color:\"" + 부문색[k] + "\",data:[" + 단위면적당[k].ToString("0.0") + ",0]},";
            }
            차트3 += "{label:\"전기 생산\",color:\"#FFC000\",data:[0," + 전기생산.ToString("0.0") + "]},";
            차트3 += "{label:\"열 생산\",color:\"#ED7D31\",data:[0," + 열생산.ToString("0.0") + "]}]}}";
            #endregion

            return 차트1 + "," + 차트2 + "," + 차트3;
        }

        internal string Report_Before()
        {
            string s, s2;
            double d;
            string sp;
            string[][] 번호 = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");

            List<object> items = new List<object>();
            List<object> items2 = new List<object>();
            List<object> data = new List<object>();
            List<string> chart_난방소요량 = new List<string>();
            List<string> chart_냉방소요량 = new List<string>();
            List<string> chart_급탕소요량 = new List<string>();
            List<string> chart_조명소요량 = new List<string>();
            List<string> chart_공조소요량 = new List<string>();
            List<string> chart_총소요량 = new List<string>();
            List<object>[] __data = new List<object>[700];
            List<object>[] __Edata = new List<object>[700];

            int i = -1, n;
            while (++i < 700)
            {
                __data[i] = new List<object>();
                __Edata[i] = new List<object>();
            }


            string charts = "";

            i = -1;
            while (++i < 번호.Length)
            {
                #region 건물정보
                string[][] Value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트명,주소,지역,지역구분,준공시기,연면적,건축면적,지상층수,지하층수,작성자회사,작성자,작성시기,프로젝트번호,프로젝트유형,건물용도");
                if (Value.Length > 0)
                {
                    __data[0].Add(new { idx = i, val = Value[0][0] }); //프로젝트명
                    __data[1].Add(new { idx = i, val = Value[0][1] }); //주소
                    __data[2].Add(new { idx = i, val = Value[0][2] }); //지역
                    __data[3].Add(new { idx = i, val = Value[0][3] }); //지역구분
                    __data[4].Add(new { idx = i, val = Value[0][4] }); //준공시기
                    __data[5].Add(new { idx = i, val = Program.UTIL.ToDoubleOrZero(Value[0][5]).ToString("0.00") }); //연면적
                    __data[6].Add(new { idx = i, val = Program.UTIL.ToDoubleOrZero(Value[0][6]).ToString("0.00") }); //건축면적
                    __data[7].Add(new { idx = i, val = Value[0][7] }); //지상층수
                    __data[8].Add(new { idx = i, val = Value[0][8] }); //지하층수
                    __data[9].Add(new { idx = i, val = Value[0][9] }); //작성자회사
                    __data[10].Add(new { idx = i, val = Value[0][10] }); //작성자
                    __data[11].Add(new { idx = i, val = Value[0][11] }); //작성시기      
                    __data[136].Add(new { idx = i, val = Value[0][12] }); //프로젝트번호
                    __data[137].Add(new { idx = i, val = Value[0][0]+ " 검토보고서" }); //프로젝트 명칭 
                    __data[138].Add(new { idx = i, val = Value[0][13] }); //프로젝트유형
                    __data[139].Add(new { idx = i, val = Value[0][14] }); //건물용도   
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "projectName", data = __data[0] });
                data.Add(new { cname = "buildinglocation", data = __data[1] });
                data.Add(new { cname = "climate", data = __data[2] });
                data.Add(new { cname = "bylawclimate", data = __data[3] });
                data.Add(new { cname = "constructiondate", data = __data[4] });
                data.Add(new { cname = "grossarea", data = __data[5] });
                data.Add(new { cname = "buildingarea", data = __data[6] });
                data.Add(new { cname = "aboveground", data = __data[7] });
                data.Add(new { cname = "underground", data = __data[8] });
                data.Add(new { cname = "reviewercompany", data = __data[9] });
                data.Add(new { cname = "reviewername", data = __data[10] });
                data.Add(new { cname = "reviewdate", data = __data[11] });
                data.Add(new { cname = "projectnum", data = __data[136] });
                data.Add(new { cname = "projectName2", data = __data[137] });
                data.Add(new { cname = "projectType", data = __data[138] });
                data.Add(new { cname = "buildingType", data = __data[139] });
                #endregion
                #region 온실가스정보

                // 단위면적당CO2  
                
                string[][] 존정보 = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호, 일일급탕요구량,순바닥면적","");

                //총순바닥면적 구하기
                double 순바닥면적 = 0;
                
                for(int l =0; l < 존정보.Length; l++)
                {
                    순바닥면적 += Program.UTIL.ToDoubleOrZero(존정보[l][2]);
                }
                double[] 부문면적 = Calc_부문별면적(번호[i][0]);
                //요구량값 가져오기
                double[] 난방요구량 = new double[12], 냉방요구량 = new double[12], 급탕요구량 = new double[12], 조명요구량 = new double[12], 공조요구량 = new double[12];
                             
                for (int mt = 0; mt < 12; mt++)
                {
                    string[][] heat = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "Qb_mth", "난방_냉방 = '난방' and 월='" + (mt + 1).ToString() + "월'");
                    if (heat.Length > 0)
                    {
                        for (int h = 0; h < heat.Length; h++)
                        {
                            난방요구량[mt] += Program.UTIL.ToDoubleOrZero(heat[h][0]);
                        }
                    }
                    string[][] cool = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "Qb_mth", "난방_냉방 = '냉방' and 월='" + (mt + 1).ToString() + "월'");
                    if (cool.Length > 0)
                    {
                        for (int h = 0; h < cool.Length; h++)
                        {
                             냉방요구량[mt] += Program.UTIL.ToDoubleOrZero(cool[h][0]);
                        }
                    }
                    string[][] hotw = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Zone_52016_Result", "존번호, dwd_mth", "월='" + (mt + 1).ToString() + "월'");
                    if (hotw.Length > 0)
                    {
                        for(int aaa = 0; aaa<hotw.Length ; aaa++)
                        {
                            for (int k = 0; k < 존정보.Length; k++)
                            {
                                if (존정보[k][0] == hotw[aaa][0])
                                {
                                    급탕요구량[mt] += Program.UTIL.ToDoubleOrZero(hotw[aaa][1]) * Program.UTIL.ToDoubleOrZero(존정보[k][1]);
                                }
                            }
                        }
                    }
                   
                    string[][] 요구량2 = Program.DB.getValue(DB.type.ProjDB, "Zone_LightResult", "Final_kWh", "월 ='" + (mt + 1).ToString() + "월'");
                    if (요구량2.Length > 0)
                    {
                        for (int h = 0; h < 요구량2.Length; h++)
                        {
                            조명요구량[mt] += Program.UTIL.ToDoubleOrZero(요구량2[h][0]);
                        }
                    }
                    string[][] 요구량3 = Program.DB.getValue(DB.type.ProjDB, "AHUSystem_Result", "공조요구량,순공조요구량", "월 ='" + (mt + 1).ToString() + "월'");
                    if (요구량3.Length > 0)
                    {
                        for (int h = 0; h < 요구량3.Length; h++)
                        {
                            공조요구량[mt] += Math.Max(0, Program.UTIL.ToDoubleOrZero(요구량3[h][0]) - Program.UTIL.ToDoubleOrZero(요구량3[h][1]));
                        }
                    }
                }
                //요구량값 구하기
                double 난방요 = 0, 냉방요 = 0, 급탕요 = 0, 조명요 = 0, 공조요 = 0, 탄소배출량=0, 요구량합계=0;
                for(int val = 0; val<12; val++)
                {
                    난방요 += 난방요구량[val];
                    냉방요 += 냉방요구량[val];
                    급탕요 += 급탕요구량[val];
                    조명요 += 조명요구량[val];
                    공조요 += 공조요구량[val];
                }
                요구량합계 = 면적당(난방요, 부문면적[0]) + 면적당(냉방요, 부문면적[1]) + 면적당(급탕요, 부문면적[2]) + 면적당(조명요, 부문면적[3]) + 면적당(공조요, 부문면적[4]);
                __data[140].Add(new { idx = i, val = 면적당(난방요, 부문면적[0]).ToString("0.0")}); //난방에너지요구량
                __data[141].Add(new { idx = i, val = 면적당(냉방요, 부문면적[1]).ToString("0.0")}); //냉방에너지요구량
                __data[142].Add(new { idx = i, val = 면적당(급탕요, 부문면적[2]).ToString("0.0")}); //급탕에너지요구량
                __data[143].Add(new { idx = i, val = 면적당(조명요, 부문면적[3]).ToString("0.0") }); //조명에너지요구량
                __data[144].Add(new { idx = i, val = 면적당(공조요, 부문면적[4]).ToString("0.0") }); //공조에너지요구량
                __data[145].Add(new { idx = i, val = 순바닥면적.ToString("0.00") }); //순바닥면적
                __data[146].Add(new { idx = i, val = 요구량합계.ToString("#,##0") }); //요구량합계

                data.Add(new { cname = "heatingNeeds", data = __data[140] });
                data.Add(new { cname = "coolingNeeds", data = __data[141] });
                data.Add(new { cname = "hotwaterNeeds", data = __data[142] });
                data.Add(new { cname = "lightNeeds", data = __data[143] });
                data.Add(new { cname = "ventNeeds", data = __data[144] });
                data.Add(new { cname = "energyArea", data = __data[145] });
                data.Add(new { cname = "sumNeeds", data = __data[146] });

                #endregion
                #region 외벽정보
                Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='외벽'");
                if (Value.Length > 0)
                {
                    __Edata[0].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                    __Edata[1].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionWall AS b ON a.구조체번호 = b.번호");
                if (Value.Length > 0)
                {
                    double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                    for (int k = 0; k < Value.Length; k++)
                    {
                        Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                    Uvalue = Uvalue / Total_Area;
                    RuleValue = RuleValue / Total_Area;
                    __Edata[2].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                    __Edata[3].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                    __Edata[4].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //외벽 유효 열관류율
                    __Edata[5].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //외벽 법규 열관류율
                    d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[6].Add(new { idx = i, val = sp }); //법규 열관류율                     
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "wall_count", data = __Edata[0] });
                data.Add(new { cname = "wall_count2", data = __Edata[1] });
                data.Add(new { cname = "wall_area", data = __Edata[2] }); ;
                data.Add(new { cname = "wall_area2", data = __Edata[3] });
                data.Add(new { cname = "wall_uvalue", data = __Edata[4] });
                data.Add(new { cname = "wall_rulevalue", data = __Edata[5] });
                data.Add(new { cname = "wall_rulevalue_point", data = __Edata[6] });
                #endregion
                #region 지붕정보
                Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='지붕'");
                if (Value.Length > 0)
                {
                    __Edata[7].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                    __Edata[8].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionRoof AS b ON a.구조체번호 = b.번호");
                if (Value.Length > 0)
                {
                    double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                    for (int k = 0; k < Value.Length; k++)
                    {
                        Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                    Uvalue = Uvalue / Total_Area;
                    RuleValue = RuleValue / Total_Area;
                    __Edata[9].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                    __Edata[10].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                    __Edata[11].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //지붕 유효 열관류율
                    __Edata[12].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //지붕 법규 열관류율     
                    d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[13].Add(new { idx = i, val = sp }); //법규 열관류율                
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "roof_count", data = __Edata[7] });
                data.Add(new { cname = "roof_count2", data = __Edata[8] });
                data.Add(new { cname = "roof_area", data = __Edata[9] });
                data.Add(new { cname = "roof_area2", data = __Edata[10] });
                data.Add(new { cname = "roof_uvalue", data = __Edata[11] });
                data.Add(new { cname = "roof_rulevalue", data = __Edata[12] });
                data.Add(new { cname = "roof_rulevalue_point", data = __Edata[13] });
                #endregion
                #region 최하층바닥정보
                Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='최하층바닥'");
                if (Value.Length > 0)
                {
                    __Edata[14].Add(new { idx = i, val = Value.Length }); //바닥 유형 
                    __Edata[15].Add(new { idx = i, val = Value.Length }); //바닥 유형 개수
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionFloor AS b ON a.구조체번호 = b.번호");
                if (Value.Length > 0)
                {
                    double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                    for (int k = 0; k < Value.Length; k++)
                    {
                        Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                    Uvalue = Uvalue / Total_Area;
                    RuleValue = RuleValue / Total_Area;
                    __Edata[16].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                    __Edata[17].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                    __Edata[18].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //바닥 유효 열관류율
                    __Edata[19].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //바닥 법규 열관류율  
                    d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[20].Add(new { idx = i, val = sp }); //법규 열관류율                   
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "floor_count", data = __Edata[14] });
                data.Add(new { cname = "floor_count2", data = __Edata[15] });
                data.Add(new { cname = "floor_area", data = __Edata[16] });
                data.Add(new { cname = "floor_area2", data = __Edata[17] });
                data.Add(new { cname = "floor_uvalue", data = __Edata[18] });
                data.Add(new { cname = "floor_rulevalue", data = __Edata[19] });
                data.Add(new { cname = "floor_rulevalue_point", data = __Edata[20] });
                #endregion
                #region 창호정보
                Value = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='창호'");
                if (Value.Length > 0)
                {
                    __Edata[21].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                    __Edata[22].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.창호유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN SubWindow AS b ON a.구조체번호 = b.번호");
                if (Value.Length > 0)
                {
                    double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                    for (int k = 0; k < Value.Length; k++)
                    {
                        Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                    Uvalue = Uvalue / Total_Area;
                    RuleValue = RuleValue / Total_Area;
                    __Edata[23].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                    __Edata[24].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                    __Edata[25].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //창호 유효 열관류율
                    __Edata[26].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //창호 법규 열관류율  
                    d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[27].Add(new { idx = i, val = sp }); //법규 열관류율               
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "win_count", data = __Edata[21] });
                data.Add(new { cname = "win_count2", data = __Edata[22] });
                data.Add(new { cname = "win_area", data = __Edata[23] });
                data.Add(new { cname = "win_area2", data = __Edata[24] });
                data.Add(new { cname = "win_uvalue", data = __Edata[25] });
                data.Add(new { cname = "win_rulevalue", data = __Edata[26] });
                data.Add(new { cname = "win_rulevalue_point", data = __Edata[27] });
                #endregion
                #region 커튼월창정보
                Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='커튼월창'");

                __Edata[28].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                __Edata[29].Add(new { idx = i, val = Value.Length }); //창호 유형 개수

                double Total_Area_CW = 0, Uvalue_CW = 0, RuleValue_CW = 0;
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유리부분유효열관류율,b.법규유리부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='유리부분'");
                for (int k = 0; k < Value.Length; k++)
                {
                    if (Value.Length > 0)
                    {
                        Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.패널부분유효열관류율,b.법규패널부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='패널부분'");
                for (int k = 0; k < Value.Length; k++)
                {
                    if (Value.Length > 0)
                    {
                        Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                }
                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.출입문부분유효열관류율,b.법규출입문부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='출입문부분'");
                for (int k = 0; k < Value.Length; k++)
                {
                    if (Value.Length > 0)
                    {
                        Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                }
                Uvalue_CW = double.IsNaN(Uvalue_CW / Total_Area_CW) ? 0 : Uvalue_CW / Total_Area_CW;
                RuleValue_CW = double.IsNaN(RuleValue_CW / Total_Area_CW) ? 0 : RuleValue_CW / Total_Area_CW;
                __Edata[30].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                __Edata[31].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                __Edata[32].Add(new { idx = i, val = Uvalue_CW.ToString("0.00") }); //커튼월창 유효 열관류율
                __Edata[33].Add(new { idx = i, val = RuleValue_CW.ToString("0.00") }); //커튼월창 법규 열관류율 
                d = RuleValue_CW / Uvalue_CW * 100; if (d >= 100) { d = 100; }
                if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                __Edata[34].Add(new { idx = i, val = sp }); //법규 열관류율   

                data.Add(new { cname = "cw_count", data = __Edata[28] });
                data.Add(new { cname = "cw_count2", data = __Edata[29] });
                data.Add(new { cname = "cw_area", data = __Edata[30] });
                data.Add(new { cname = "cw_area2", data = __Edata[31] });
                data.Add(new { cname = "cw_uvalue", data = __Edata[32] });
                data.Add(new { cname = "cw_rulevalue", data = __Edata[33] });
                data.Add(new { cname = "cw_rulevalue_point", data = __Edata[34] });
                #endregion
                #region 출입문정보
                Value = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='외부출입문'");
                __Edata[35].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수
                __Edata[36].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수

                Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.문유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionDoor AS b ON a.구조체번호 = b.번호");
                if (Value.Length > 0)
                {
                    double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                    for (int k = 0; k < Value.Length; k++)
                    {
                        Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                        Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                        RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                    }
                    Uvalue = double.IsNaN(Uvalue / Total_Area) ? 0 : Uvalue / Total_Area;
                    RuleValue = double.IsNaN(RuleValue / Total_Area) ? 0 : RuleValue / Total_Area;
                    __Edata[37].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                    __Edata[38].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                    __Edata[39].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //출입문 유효 열관류율
                    __Edata[40].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //출입문 법규 열관류율   
                    d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[41].Add(new { idx = i, val = sp }); //법규 열관류율     
                }
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "door_count", data = __Edata[35] });
                data.Add(new { cname = "door_count2", data = __Edata[36] });
                data.Add(new { cname = "door_area", data = __Edata[37] });
                data.Add(new { cname = "door_area2", data = __Edata[38] });
                data.Add(new { cname = "door_uvalue", data = __Edata[39] });
                data.Add(new { cname = "door_rulevalue", data = __Edata[40] });
                data.Add(new { cname = "door_rulevalue_point", data = __Edata[41] });
                #endregion
                #region 기밀
                double n50 = 0;
                string[][] nValue = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "n50");
                if (nValue.Length > 0)
                {
                    n50 = Program.UTIL.ToDoubleOrZero(nValue[0][0]);
                    __Edata[42].Add(new { idx = i, val =n50.ToString("0.00") }); //n50
                    __Edata[43].Add(new { idx = i, val = (0.6).ToString("0.00") }); //패시브하우스 n50
                }
                double CMH = 0;
                double CMH_rule = 0;
                double Volume = 0;
                string[][] ZoneV = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적,천장고", "");
                if (ZoneV.Length > 0)
                {
                    for (int a = 0; a < ZoneV.Length; a++)
                    {
                        Volume += Program.UTIL.ToDoubleOrZero(ZoneV[a][0]) * Program.UTIL.ToDoubleOrZero(ZoneV[a][1]);
                    }
                    CMH = n50 * Volume;
                    CMH_rule = 0.6 * Volume;
                    __Edata[44].Add(new { idx = i, val = CMH.ToString("#,##0") });
                    __Edata[45].Add(new { idx = i, val = CMH_rule.ToString("#,##0") });
                }
                d = 0.6 / n50 * 100; if (d >= 100) { d = 100; }
                if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                __Edata[46].Add(new { idx = i, val = sp }); // 패시브 0.6회
                data.Add(new { cname = "n50", data = __Edata[42] });
                data.Add(new { cname = "n50_rule", data = __Edata[43] });
                data.Add(new { cname = "cmh", data = __Edata[44] });
                data.Add(new { cname = "cmh_rule", data = __Edata[45] });
                data.Add(new { cname = "n50_rulevalue_point", data = __Edata[46] });


                #endregion
                #region 열교
                double utb = 0, area_wall = 0, area_roof = 0, area_floor = 0, area_sum=0;
                string[][] tValue = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "외벽dUtb,지붕dUtb,바닥dUtb");
                if (tValue.Length > 0)
                {
                    string[][] ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='외벽'");
                    if (ZoneE.Length > 0)
                    {
                        utb += Program.UTIL.ToDoubleOrZero(tValue[0][0]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                        area_sum +=  Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                    }
                    ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='지붕'");
                    if (ZoneE.Length > 0)
                    {
                        utb += Program.UTIL.ToDoubleOrZero(tValue[0][1]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                        area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                    }
                    ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='최하층바닥'");
                    if (ZoneE.Length > 0)
                    {
                        utb += Program.UTIL.ToDoubleOrZero(tValue[0][2]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                        area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                    }
                    utb = utb / area_sum;
                    __Edata[47].Add(new { idx = i, val = utb.ToString("0.00") });
                    __Edata[48].Add(new { idx = i, val = (0.1).ToString("0.00") });
                }
                d = 0.1 / utb * 100; if (d >= 100) { d = 100; }
                if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                __Edata[49].Add(new { idx = i, val = sp }); //0.1 W/m2k
                Value = Program.DB.getValue(DB.type.ProjDB, "ThermalBridge_3D", "Sum(열교길이)");
                data.Add(new { cname = "tb_length", data = new[] { new { idx = i, val = Program.UTIL.doubleComa(Value.Length > 0 ? Value[0][0] : "0", 1) } } });
                data.Add(new { cname = "tb_length2", data = new[] { new { idx = i, val = Program.UTIL.doubleComa(Value.Length > 0 ? Value[0][0] : "0", 1) } } });
                data.Add(new { cname = "utb", data = __Edata[47] });
                data.Add(new { cname = "utb_rule", data = __Edata[48] });
                data.Add(new { cname = "utb_rulevalue_point", data = __Edata[49] });
                #endregion
                #region 난방설비
                string[][] Hvalue = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러종류,외기히트펌프번호,흡수식온수기번호,지역난방번호,태양열번호,지열히트펌프번호,지하수히트펌프번호", "");
                string[][] count_ = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러대수,외기히트펌프대수,흡수식온수기대수,지역난방번호,모듈개수,지열히트펌프대수,지하수히트펌프대수", "");
                if (Hvalue.Length > 0 && count_.Length > 0)
                {
                    double power = 0, power_tot =0, eta=0, eta_rule = 0; string unit="W/W"; 
                    string[][] SystemValue;
                    for (int a = 0; a < Hvalue.Length; a++)
                    {
                        //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                        if (Hvalue[a][2] == "보일러")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Hvalue[a][3] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) : power ;
                                eta = power== Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? 90 : eta_rule ;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? "%" : unit;
                            }
                        }
                        else if (Hvalue[a][2] == "외기 히트펌프")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][4] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? 3.8 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? "W/W" : unit;
                            }
                        }
                        else if (Hvalue[a][2] == "흡수식온수기")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "난방용량,난방성능", "번호 ='" + Hvalue[a][5] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? 1.2 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? "W/W" : unit;
                            }
                        }
                        else if (Hvalue[a][2] == "지역난방")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Hvalue[a][6] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                            }
                        }
                        else if (Hvalue[a][2] == "지열 히트펌프")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][8] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? 3.8 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? "W/W" : unit;
                            }
                        }
                        else if (Hvalue[a][2] == "지하수 히트펌프")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][9] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? 3.8 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? "W/W" : unit;
                            }
                        }
                    }
                    __Edata[50].Add(new { idx = i, val = Hvalue.Length }); //개수
                    __Edata[51].Add(new { idx = i, val = Hvalue.Length }); //개수
                    __Edata[52].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[53].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[54].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                    __Edata[55].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                    __Edata[56].Add(new { idx = i, val = unit }); //효율 단위
                    __Edata[57].Add(new { idx = i, val = unit }); //권장효율 단위
                    d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[58].Add(new { idx = i, val = sp });

                    data.Add(new { cname = "h_count", data = __Edata[50] });
                    data.Add(new { cname = "h_count2", data = __Edata[51] });
                    data.Add(new { cname = "h_power", data = __Edata[52] });
                    data.Add(new { cname = "h_power2", data = __Edata[53] });
                    data.Add(new { cname = "h_eta", data = __Edata[54] });
                    data.Add(new { cname = "h_eta_rule", data = __Edata[55] });
                    data.Add(new { cname = "h_unit", data = __Edata[56] });
                    data.Add(new { cname = "h_unit2", data = __Edata[57] });
                    data.Add(new { cname = "h_point", data = __Edata[58] });
                }

                #endregion
                #region 급탕설비
                string[][] Dvalue = Program.DB.getValue(DB.type.ProjDB, "DHWSystem_Form", "번호,명칭,주요설비,보일러종류,히트펌프번호,지역난방번호", "");
                string[][] count__= Program.DB.getValue(DB.type.ProjDB, "DHWSystem_Form", "번호,명칭,주요설비,보일러대수,히트펌프대수,지역난방번호", "");
                if (Dvalue.Length > 0 && count__.Length > 0)
                {
                    double power = 0, power_tot = 0, eta = 0, eta_rule = 0; string unit = "W/W";
                    string[][] SystemValue;
                    for (int a = 0; a < Dvalue.Length; a++)
                    {
                        //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                        if (Dvalue[a][2] == "보일러")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Dvalue[a][3] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? 90 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? "%" : unit;
                            }
                        }
                        else if (Dvalue[a][2] == "외기 히트펌프")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DHWHP", "급탕정격용량,급탕정격COP", "번호 ='" + Dvalue[a][4] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? 3.8 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? "W/W" : unit;
                            }
                        }
                        else if (Dvalue[a][2] == "지역난방")
                        {
                            SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Dvalue[a][5] + "'");
                            if (SystemValue.Length > 0)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                            }
                        }
                    }
                    __Edata[60].Add(new { idx = i, val = Dvalue.Length }); //개수
                    __Edata[61].Add(new { idx = i, val = Dvalue.Length }); //개수
                    __Edata[62].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[63].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[64].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                    __Edata[65].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                    __Edata[66].Add(new { idx = i, val = unit }); //효율 단위
                    __Edata[67].Add(new { idx = i, val = unit }); //권장효율 단위
                    d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[68].Add(new { idx = i, val = sp });

                    data.Add(new { cname = "w_count", data = __Edata[60] });
                    data.Add(new { cname = "w_count2", data = __Edata[61] });
                    data.Add(new { cname = "w_power", data = __Edata[62] });
                    data.Add(new { cname = "w_power2", data = __Edata[63] });
                    data.Add(new { cname = "w_eta", data = __Edata[64] });
                    data.Add(new { cname = "w_eta_rule", data = __Edata[65] });
                    data.Add(new { cname = "w_unit", data = __Edata[66] });
                    data.Add(new { cname = "w_unit2", data = __Edata[67] });
                    data.Add(new { cname = "w_point", data = __Edata[68] });
                }

                #endregion
                #region 냉방설비
                string[][] Cvalue = Program.DB.getValue(DB.type.ProjDB, "CoolingSystem_Form", "냉방출력,냉방성능", "");
                if(Cvalue.Length > 0)
                {
                    double power_tot = 0, power_max = 0, eta =0, eta_rule =3.4 ;
                    for(int a =0; a< Cvalue.Length; a++)
                    {
                        power_tot += Program.UTIL.ToDoubleOrZero(Cvalue[a][0]);
                        power_max =  power_max < Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][0]) : power_max;
                        eta = power_max == Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][1]) : eta;
                    }
                    __Edata[70].Add(new { idx = i, val = Cvalue.Length }); //개수
                    __Edata[71].Add(new { idx = i, val = Cvalue.Length }); //개수
                    __Edata[72].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[73].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                    __Edata[74].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                    __Edata[75].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                    d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[76].Add(new { idx = i, val = sp });
                    data.Add(new { cname = "c_count", data = __Edata[70] });
                    data.Add(new { cname = "c_count2", data = __Edata[71] });
                    data.Add(new { cname = "c_power", data = __Edata[72] });
                    data.Add(new { cname = "c_power2", data = __Edata[73] });
                    data.Add(new { cname = "c_eta", data = __Edata[74] });
                    data.Add(new { cname = "c_eta_rule", data = __Edata[75] });
                    data.Add(new { cname = "c_point", data = __Edata[76] });
                }
                #endregion
                #region 조명정보   
                string light_count; double light_density = 0; double light_eta_avg = 0; double light_eta_rule = 0; double light_point = 0; double light_area = 0; double light_density_area = 0;
                Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneLighting_form", "조명번호");
                if (Value.Length > 0)
                {
                    light_count = "-";
                    for (int a = 0; a < Value.Length; a++)
                    {
                        string[][] 조명존 = Program.DB.querySQL(DB.type.ProjDB, "Select a.번호,a.순바닥면적,a.조명밀도,a.등기구명칭,a.광효율,a.자연채광유형,b.기존존 From ZoneLighting_form as a Inner Join ZoneGeneral_Form as b on a.번호 =b.존번호 where a.조명번호='" + Value[a][0] + "'");
                        if (조명존.Length > 0)
                        {
                            for (int aa = 0; aa < 조명존.Length; aa++)
                            {
                                light_area = Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                light_density += Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][2]);
                                light_density_area += Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                light_eta_avg = Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][4]);
                            }
                        }
                    }
                    light_density = light_density_area > 0 ? light_density / light_density_area : 0;
                    light_eta_avg = light_eta_avg / light_area;
                    light_eta_rule = 70;
                    light_point = Math.Min(100, light_eta_avg / light_eta_rule * 100);
                    __Edata[80].Add(new { idx = i, val = light_count }); //개수 
                    __Edata[81].Add(new { idx = i, val = light_count }); //개수 
                    __Edata[82].Add(new { idx = i, val = light_density.ToString("0.0")  }); //용량
                    __Edata[83].Add(new { idx = i, val = light_density.ToString("0.0") }); //용량
                    __Edata[84].Add(new { idx = i, val = light_eta_avg.ToString("0")  }); //성능
                    __Edata[85].Add(new { idx = i, val = light_eta_rule.ToString("0")}); //권장 성능                
                    d = light_point;
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[86].Add(new { idx = i, val = sp }); //성능점수       
                    data.Add(new { cname = "l_count", data = __Edata[80] });
                    data.Add(new { cname = "l_count2", data = __Edata[81] });
                    data.Add(new { cname = "l_power", data = __Edata[82] });
                    data.Add(new { cname = "l_power2", data = __Edata[83] });
                    data.Add(new { cname = "l_eta", data = __Edata[84] });
                    data.Add(new { cname = "l_eta_rule", data = __Edata[85] });
                    data.Add(new { cname = "l_point", data = __Edata[86] });
                }

                #endregion
                #region 태양광정보   
                double pv_count = 0; double pv_power = 0; double pv_eta_avg = 0; string pv_eta_rule = "-"; double pv_point = 0;
                Value = Program.DB.querySQL(DB.type.ProjDB, "Select a.번호,a.명칭,a.모듈번호,a.개수,a.개수,a.용량,a.면적,b.CELLTYPE,b.Kpk From PV_Form as a inner Join User_PV as b on a.모듈번호=b.번호");
                if (Value.Length > 0)
                {

                    for (int a = 0; a < Value.Length; a++)
                    {
                        pv_count += Program.UTIL.ToDoubleOrZero(Value[a][3]);
                        pv_power += Program.UTIL.ToDoubleOrZero(Value[a][5]);
                        pv_eta_avg += Program.UTIL.ToDoubleOrZero(Value[a][8]) * Program.UTIL.ToDoubleOrZero(Value[a][5])*100;
                    }
                    pv_eta_avg = pv_eta_avg / pv_power;
                    pv_point = 100;
                    __Edata[90].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                    __Edata[91].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                    __Edata[92].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                    __Edata[93].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                    __Edata[94].Add(new { idx = i, val = pv_eta_avg.ToString("0.0")  }); //성능
                    __Edata[95].Add(new { idx = i, val = pv_eta_rule.ToString() }); //권장 성능                
                    d = pv_point;
                    if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                    else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                    sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                    __Edata[96].Add(new { idx = i, val = sp }); //성능점수    
                }
                data.Add(new { cname = "pv_count", data = __Edata[90] });
                data.Add(new { cname = "pv_count2", data = __Edata[91] });
                data.Add(new { cname = "pv_power", data = __Edata[92] });
                data.Add(new { cname = "pv_power2", data = __Edata[93] });
                data.Add(new { cname = "pv_eta_avg", data = __Edata[94] });
                data.Add(new { cname = "pv_eta_rule", data = __Edata[95] });
                data.Add(new { cname = "pv_point", data = __Edata[96] });
                #endregion
                #region 공조정보
                {
                    double AHU_volume = 0, AHU_recovery_volume = 0, AHU_eta = 0;
                    bool AHU_eta_missing = false;
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select b.급기풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_AHU as b on a.번호=b.번호 Where a.유형='공조기' Union All Select b.팬풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_HRV as b on a.번호=b.번호 Where a.유형='열회수기'");
                    for (int a = 0; a < Value.Length; a++)
                    {
                        double volume = Program.UTIL.ToDoubleOrZero(Value[a][0]);
                        if (volume <= 0) { continue; }
                        AHU_volume += volume;
                        if (string.IsNullOrEmpty(Value[a][2]) || Value[a][2] == "없음") { continue; }
                        double efficiency;
                        if (!double.TryParse(Value[a][1], out efficiency)) { AHU_eta_missing = true; continue; }
                        AHU_recovery_volume += volume;
                        AHU_eta += volume * efficiency;
                    }
                    __Edata[204].Add(new { idx = i, val = AHU_volume > 0 ? AHU_volume.ToString("#,##0") : "-" });
                    __Edata[205].Add(new { idx = i, val = AHU_recovery_volume > 0 && !AHU_eta_missing ? (AHU_eta / AHU_recovery_volume).ToString("0.0") : "-" });
                    data.Add(new { cname = "ahu_volume", data = __Edata[204] });
                    data.Add(new { cname = "ahu_eta", data = __Edata[205] });
                }
                #endregion
                #region 풍력정보
                {
                    double WP_power = 0;
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select a.설치대수,b.정격출력 From WindPower_Form as a Inner Join User_WP as b on a.풍력=b.번호");
                    for (int a = 0; a < Value.Length; a++)
                    {
                        WP_power += Program.UTIL.ToDoubleOrZero(Value[a][0]) * Program.UTIL.ToDoubleOrZero(Value[a][1]) / 1000;
                    }
                    __Edata[201].Add(new { idx = i, val = WP_power > 0 ? WP_power.ToString("#,##0.0") : "-" });
                    __Edata[203].Add(new { idx = i, val = "-" });
                    data.Add(new { cname = "wp_power", data = __Edata[201] });
                    data.Add(new { cname = "wp_eta", data = __Edata[203] });
                }
                #endregion
                #region 연료전지정보
                {
                    double FC_power = 0, FC_fuel = 0;
                    bool FC_eta_missing = false;
                    ArrayList FC_Num = new ArrayList();
                    // 기존 계산 순서대로 난방을 먼저 읽고 공유 급탕 설비는 중복 집계하지 않는다.
                    Value = Program.DB.querySQL(DB.type.ProjDB, "Select 연료전지번호,연료전지대수 From HeatingSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지' Union All Select 연료전지번호,연료전지대수 From DHWSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지'");
                    for (int a = 0; a < Value.Length; a++)
                    {
                        string[] FC_numbers = Value[a][0].Split('+');
                        string[] FC_counts = Value[a][1].Split('+');
                        for (int fcIndex = 0; fcIndex < FC_numbers.Length && fcIndex < FC_counts.Length; fcIndex++)
                        {
                            if (string.IsNullOrEmpty(FC_numbers[fcIndex]) || FC_Num.Contains(FC_numbers[fcIndex])) { continue; }
                            FC_Num.Add(FC_numbers[fcIndex]);
                            string[][] FCValue = Program.DB.getValue(DB.type.ProjDB, "User_FC", "전기출력,전기효율", "번호='" + FC_numbers[fcIndex].Replace("'", "''") + "'");
                            if (FCValue.Length == 0) { continue; }
                            double power = Program.UTIL.ToDoubleOrZero(FCValue[0][0]) * Program.UTIL.ToDoubleOrZero(FC_counts[fcIndex]);
                            if (power <= 0) { continue; }
                            FC_power += power;
                            double eta = Program.UTIL.ToDoubleOrZero(FCValue[0][1]);
                            if (eta <= 0) { FC_eta_missing = true; continue; }
                            FC_fuel += power / (eta / 100);
                        }
                    }
                    __Edata[200].Add(new { idx = i, val = FC_power > 0 ? FC_power.ToString("#,##0.0") : "-" });
                    __Edata[202].Add(new { idx = i, val = FC_fuel > 0 && !FC_eta_missing ? (FC_power / FC_fuel * 100).ToString("0.0") : "-" });
                    data.Add(new { cname = "fc_power", data = __Edata[200] });
                    data.Add(new { cname = "fc_eta", data = __Edata[202] });
                }
                #endregion

                #region 소요량
                double[] 난방 = new double[12], 냉방 = new double[12], 급탕 = new double[12], 조명 = new double[12], 공조 = new double[12], 기저 = new double[12], 신재생 = new double[12], 총전기 = new double[12], 총가스 = new double[12], 총소요량 = new double[12];
                double 연간소요량 = 0, 연간전기 = 0, 연간가스 = 0;
                for (int mth = 0; mth < 12; mth++)
                {
                    string[][] RES1 = Program.DB.getValue(DB.type.ProjDB,"RESystem_Result","SUM(총에너지)", "생산유형='전기'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                    string[][] RES2 = Program.DB.getValue(DB.type.ProjDB, "RESystem_Result", "SUM(총에너지)", "생산유형='열'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                    string[][] Final1 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                    string[][] Final2 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "not 연료='전기' and not 연료='전체'  and 월 ='" + (mth + 1).ToString() + "월'");
                    if (Final1.Length > 0)
                    {
                        난방[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][0]);
                        냉방[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][1]);
                        급탕[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][2]);
                        조명[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][3]);
                        공조[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][4]);
                        if (Final1[0][5] != null && Final1[0][5] != "")
                        {
                            기저[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][5]);
                        }
                        if (RES1.Length > 0 && RES1[0][0]!="")
                        { 신재생[mth] = Program.UTIL.ToDoubleOrZero(RES1[0][0]); }
                        총전기[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][7]) - 기저[mth] ;
                    }
                    if (Final2.Length > 0)
                    {
                        난방[mth] = 난방[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][0]);
                        냉방[mth] = 냉방[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][1]);
                        급탕[mth] = 급탕[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][2]);
                        조명[mth] = 조명[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][3]);
                        공조[mth] = 공조[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][4]);
                        if (Final2[0][5] != null && Final2[0][5] != "")
                        {
                            기저[mth] =  Program.UTIL.ToDoubleOrZero(Final2[0][5]);
                        }
                        if (RES2.Length > 0 && RES2[0][0] != "")
                        {
                            신재생[mth] = 신재생[mth] + Program.UTIL.ToDoubleOrZero(RES2[0][0]);
                        }
                        총가스[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][7]) - 기저[mth];
                    }

                    난방[mth] = double.IsNaN(난방[mth]) ? 0 : 난방[mth];
                    냉방[mth] = double.IsNaN(냉방[mth]) ? 0 : 냉방[mth];
                    급탕[mth] = double.IsNaN(급탕[mth]) ? 0 : 급탕[mth];
                    조명[mth] = double.IsNaN(조명[mth]) ? 0 : 조명[mth];
                    공조[mth] = double.IsNaN(공조[mth]) ? 0 : 공조[mth];
                    신재생[mth] = double.IsNaN(신재생[mth]) ? 0 : 신재생[mth];
                    기저[mth] = double.IsNaN(기저[mth]) ? 0 : 기저[mth];
                    총가스[mth] = double.IsNaN(총가스[mth]) ? 0 : 총가스[mth];
                    총전기[mth] = double.IsNaN(총전기[mth]) ? 0 : 총전기[mth];

                    총소요량[mth] = 총전기[mth] + 총가스[mth];

                }


                double 난방소 = 0, 냉방소 = 0, 급탕소 = 0, 조명소 = 0, 공조소 = 0, 소요량합계 = 0; //단위면적당값
                for (int mth = 0; mth < 12; mth++)
                {
                    연간전기 += 총전기[mth];
                    연간가스 += 총가스[mth];
                    연간소요량 += 총소요량[mth];
                    __data[36].Add(new { idx = i * 12 + mth, val = 난방[mth].ToString("#,##0") });
                    __data[37].Add(new { idx = i * 12 + mth, val = 냉방[mth].ToString("#,##0") });
                    __data[38].Add(new { idx = i * 12 + mth, val = 급탕[mth].ToString("#,##0") });
                    __data[39].Add(new { idx = i * 12 + mth, val = 조명[mth].ToString("#,##0") });
                    __data[40].Add(new { idx = i * 12 + mth, val = 공조[mth].ToString("#,##0") });
                    __data[41].Add(new { idx = i * 12 + mth, val = 신재생[mth].ToString("#,##0") });
                    __data[42].Add(new { idx = i * 12 + mth, val = 총소요량[mth].ToString("#,##0") });
                    난방소 += 난방[mth];
                    냉방소 += 냉방[mth];
                    급탕소 += 급탕[mth];
                    조명소 += 조명[mth];
                    공조소 += 공조[mth];
                }
                double tCO2 = 연간전기 * 0.4747 / 1000000 * 1000 + 연간가스 / 38.9 / 0.277778 * 38.5 * 15.236 / 1000000 * 44 / 12 * 1000 / 1000;
                double TOE = 연간전기 * 0.00023 + 연간가스 / 38.9 / 0.277778 * 0.00103;
                double 연간1차 = 연간전기 * 2.75 + 연간가스  *1.1;

                난방소 = 면적당(난방소, 부문면적[0]);
                냉방소 = 면적당(냉방소, 부문면적[1]);
                급탕소 = 면적당(급탕소, 부문면적[2]);
                조명소 = 면적당(조명소, 부문면적[3]);
                공조소 = 면적당(공조소, 부문면적[4]);
                소요량합계 = 난방소 + 냉방소 + 급탕소 + 조명소 + 공조소;

                //1차에너지소요량 계산식: 지역난방,전기,가스,기름 [임시작성]
                double 난방1차=0, 냉방1차=0, 급탕1차=0, 조명1차=0, 공조1차 = 0;
                double[] 난방1 = new double[12], 냉방1 = new double[12], 급탕1 = new double[12], 조명1 = new double[12], 공조1 = new double[12];
                for (int mth = 0; mth < 12; mth++)
                {
                    string[][] Fi1 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                    string[][] Fi2 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "(연료='가스' OR 연료='기름')  and 월 ='" + (mth + 1).ToString() + "월'");
                    string[][] Fi3 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='지역난방' and 월 ='" + (mth + 1).ToString() + "월'");
                    if (Fi1.Length > 0)
                    {
                        난방1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75;
                        냉방1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75;
                        급탕1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75;
                        조명1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75;
                        공조1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75;
                    }
                    if (Fi2.Length > 0)
                    {
                        난방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][0]) *1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][0]) *1.1;
                        냉방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][1]) *1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][1]) *1.1;
                        급탕1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][2]) *1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][2]) *1.1;
                        조명1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][3]) *1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][3]) *1.1;
                        공조1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][4]) *1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][4]) * 1.1;
                    }
                    if (Fi3.Length > 0)
                    {
                        난방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][0]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][0]) *0.728;
                        냉방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][1]) *0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][1]) *0.728;
                        급탕1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][2]) *0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][2]) *0.728;
                        조명1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][3]) *0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][3]) *0.728;
                        공조1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][4]) *0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][4]) * 0.728;
                    }
                }

                for(int g= 0; g < 12; g++)
                {
                    난방1차 += 난방1[g];
                    냉방1차 += 냉방1[g];
                    급탕1차 += 급탕1[g];
                    조명1차 += 조명1[g];
                    공조1차 += 공조1[g];
                }

                // 1차에너지소요량 = Σ(부문 1차 소요량 ÷ 부문 공간 바닥면적), 자립률 = 순생산 ÷ 일차총소요량(신재생 차감 전)
                double[] 신재생1차 = Calc_신재생1차(번호[i][0]);
                double 일차소요량 = 면적당(난방1차, 부문면적[0]) + 면적당(냉방1차, 부문면적[1]) + 면적당(급탕1차, 부문면적[2]) + 면적당(조명1차, 부문면적[3]) + 면적당(공조1차, 부문면적[4]);
                double 전기생산 = 면적당(신재생1차[0], 부문면적[5]);
                double 열생산 = 면적당(신재생1차[1], 부문면적[5]);
                double 순생산 = 면적당(신재생1차[0] + 신재생1차[1] - 신재생1차[2], 부문면적[5]);
                double 일차총소요량 = Calc_일차총소요량(번호[i][0], 부문면적);
                double 자립률 = 일차총소요량 > 0 ? 순생산 / 일차총소요량 : 0;

                __data[155].Add(new { idx = i, val = 면적당(난방1차, 부문면적[0]).ToString("0.0") });
                __data[156].Add(new { idx = i, val = 면적당(냉방1차, 부문면적[1]).ToString("0.0") });
                __data[157].Add(new { idx = i, val = 면적당(급탕1차, 부문면적[2]).ToString("0.0") });
                __data[158].Add(new { idx = i, val = 면적당(조명1차, 부문면적[3]).ToString("0.0") });
                __data[159].Add(new { idx = i, val = 면적당(공조1차, 부문면적[4]).ToString("0.0") });
                __data[160].Add(new { idx = i, val = 일차소요량.ToString("#,##0") });
                __data[161].Add(new { idx = i, val = 전기생산.ToString("#,##0") });
                __data[162].Add(new { idx = i, val = 열생산.ToString("#,##0") });
                __data[163].Add(new { idx = i, val = 자립률.ToString("P1") });
                __data[165].Add(new { idx = i, val = 일차총소요량.ToString("#,##0") });


                탄소배출량 = 면적당(tCO2, 부문면적[5]) * 1000;
                __data[147].Add(new { idx = i, val = 탄소배출량.ToString("0.00") });
                __data[148].Add(new { idx = i, val = 순바닥면적.ToString("0.00") });

                __data[149].Add(new { idx = i, val = 난방소.ToString("0.00") });
                __data[150].Add(new { idx = i, val = 냉방소.ToString("0.00") });
                __data[151].Add(new { idx = i, val = 급탕소.ToString("0.00") });
                __data[152].Add(new { idx = i, val = 조명소.ToString("0.00") });
                __data[153].Add(new { idx = i, val = 공조소.ToString("0.00") });
                __data[154].Add(new { idx = i, val = 소요량합계.ToString("#,##0") });

                __data[43].Add(new { idx = i, val = (연간소요량).ToString("#,##0") }); 
                __data[44].Add(new { idx = i, val = 소요량합계.ToString("0.0") });
                __data[45].Add(new { idx = i, val = tCO2.ToString("0.0") });
                __data[46].Add(new { idx = i, val = TOE.ToString("0.0") });
                __data[53].Add(new { idx = i, val = (연간1차).ToString("#,##0") });
                __data[54].Add(new { idx = i, val = 일차소요량.ToString("0.0") });
                ////////////////////////////////////////////////////////////////////
                data.Add(new { cname = "qh_mth", data = __data[36] }); //난방에너지소요량
                data.Add(new { cname = "qc_mth", data = __data[37] }); //냉방에너지소요량
                data.Add(new { cname = "qw_mth", data = __data[38] }); //급탕에너지소요량
                data.Add(new { cname = "ql_mth", data = __data[39] }); //조명에너지소요량
                data.Add(new { cname = "qv_mth", data = __data[40] }); //공조에너지소요량
                data.Add(new { cname = "qreg_mth", data = __data[41] }); //신재생에너지생산량
                data.Add(new { cname = "qf_mth", data = __data[42] });  //총에너지소요량
                data.Add(new { cname = "qfa", data = __data[43] });
                data.Add(new { cname = "qfa_area", data = __data[44] });
                data.Add(new { cname = "tco2", data = __data[45] });
                data.Add(new { cname = "toe", data = __data[46] });
                data.Add(new { cname = "qpa", data = __data[53] });
                data.Add(new { cname = "qpa_area", data = __data[54] });

                data.Add(new { cname = "tco2Area", data = __data[147] }); //단위면적당 CO2 배출량
                data.Add(new { cname = "energyArea", data = __data[148] }); //단위면적당 CO2 배출량
                
                data.Add(new { cname = "heatingEnd", data = __data[149] }); //단위면적당 난방에너지소요량
                data.Add(new { cname = "coolingEnd", data = __data[150] }); //단위면적당 냉방에너지소요량
                data.Add(new { cname = "hotwaterEnd", data = __data[151] }); //단위면적당 급탕에너지소요량
                data.Add(new { cname = "lightEnd", data = __data[152] }); //단위면적당 조명에너지소요량
                data.Add(new { cname = "ventEnd", data = __data[153] }); //단위면적당 공조에너지소요량
                data.Add(new { cname = "sumEnd", data = __data[154] }); //단위면적당 총에너지소요량

                data.Add(new { cname = "heatingPri", data = __data[155] }); //1차난방에너지소요량
                data.Add(new { cname = "coolingPri", data = __data[156] }); //1차냉방에너지소요량
                data.Add(new { cname = "hotwaterPri", data = __data[157] }); //1차급탕에너지소요량
                data.Add(new { cname = "lightPri", data = __data[158] }); //1차조명에너지소요량
                data.Add(new { cname = "ventPri", data = __data[159] }); //1차공조에너지소요량
                data.Add(new { cname = "sumPri", data = __data[160] }); //1차총에너지소요량
                data.Add(new { cname = "elecProd", data = __data[161] }); //1차전기에너지생산량
                data.Add(new { cname = "heatProd", data = __data[162] }); //1차열에너지생산량
                data.Add(new { cname = "rer", data = __data[163] }); //자립률
                data.Add(new { cname = "totPri", data = __data[165] }); //1차에너지 총소요량

                //에너지등급
                 
                string 등급 = ZEB등급(번호[i][0], 일차소요량, 자립률);
                
                __data[164].Add(new { idx = i, val = 등급 });
                data.Add(new { cname = "zebLevel", data = __data[164] }); //등급

                List<object> 난방소요량chart = new List<object>();
                List<object> 냉방소요량chart = new List<object>();
                List<object> 급탕소요량chart = new List<object>();
                List<object> 조명소요량chart = new List<object>();
                List<object> 공조소요량chart = new List<object>();
                List<object> 기저소요량chart = new List<object>();
                for (int mth = 0; mth < 12; mth++)
                {
                    난방소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(난방[mth].ToString())), 0) + 0);
                    냉방소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(냉방[mth].ToString())), 0) + 0);
                    급탕소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(급탕[mth].ToString())), 0) + 0);
                    조명소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(조명[mth].ToString())), 0) + 0);
                    공조소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(공조[mth].ToString())), 0) + 0);
                }
                chart_난방소요량.Add(System.Text.Json.JsonSerializer.Serialize(난방소요량chart.ToArray()));
                chart_냉방소요량.Add(System.Text.Json.JsonSerializer.Serialize(냉방소요량chart.ToArray()));
                chart_급탕소요량.Add(System.Text.Json.JsonSerializer.Serialize(급탕소요량chart.ToArray()));
                chart_조명소요량.Add(System.Text.Json.JsonSerializer.Serialize(조명소요량chart.ToArray()));
                chart_공조소요량.Add(System.Text.Json.JsonSerializer.Serialize(공조소요량chart.ToArray()));
                chart_공조소요량.Add(System.Text.Json.JsonSerializer.Serialize(공조소요량chart.ToArray()));
                #endregion


                items.Add("MainReport_Before.html");
                System.Text.Json.JsonSerializer.Serialize(__data[10].ToArray());
                double max = 0;
                for (int mth = 0; mth < 12; mth++)
                {
                    if (max < 총소요량[mth])
                    {
                        max = 총소요량[mth];
                    }
                }
                Debug.Print("start");
                if (charts != "") charts += ",";
                charts += "{data:[" +
                "{type:\"bar\",barPercentage:0.4,label:\"급탕 에너지소요량 [kWh]\",data:" + chart_급탕소요량[i] + ",borderColor:\"#A9D18E\",backgroundColor:\"#A9D18E\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"공조 에너지소요량 [kWh]\",data:" + chart_공조소요량[i] + ",borderColor:\"#70AD47\",backgroundColor:\"#70AD47\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"조명 에너지소요량 [kWh]\",data:" + chart_조명소요량[i] + ",borderColor:\"#FFD966\",backgroundColor:\"#FFD966\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"난방 에너지소요량 [kWh]\",data:" + chart_난방소요량[i] + ",borderColor:\"#F4B183\",backgroundColor:\"#F4B183\",dash:false}," +
                "{type:\"bar\",barPercentage:0.4,label:\"냉방 에너지소요량 [kWh]\",data:" + chart_냉방소요량[i] + ",borderColor:\"#9DC3E6\",backgroundColor:\"#9DC3E6\",dash:false}," +
                "],max:" + (Math.Round(max / 1000) * 1000 + 500).ToString("0") + ",step:100,legend:true,stacked:true}";
                charts += "," + Report_EnergyDetail(items, data);
                s = System.Text.Json.JsonSerializer.Serialize(items.ToArray());
                s2 = System.Text.Json.JsonSerializer.Serialize(data.ToArray());
                return "init(" + s + "," + s2 + "," + "[" + charts + "])";
             }
            return null;
        }

        internal string Report_After()
        {
            string s, s2;
            double d;
            string sp;
            string[][] 번호 = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");
            string[][] res = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "기존프로젝트");
            List<object> items = new List<object>();
            List<object> items2 = new List<object>();
            List<object> data = new List<object>();
            List<string> chart_난방소요량 = new List<string>();
            List<string> chart_냉방소요량 = new List<string>();
            List<string> chart_급탕소요량 = new List<string>();
            List<string> chart_조명소요량 = new List<string>();
            List<string> chart_공조소요량 = new List<string>();
            List<string> chart_총소요량 = new List<string>();
            List<object>[] __data = new List<object>[300];
            List<object>[] __Edata = new List<object>[300];
            List<object>[] __data2 = new List<object>[300];
            List<object>[] __Edata2 = new List<object>[300];

            List<object>[] __saving = new List<object>[300];

            int i = -1, n;
            while (++i < 300)
            {
                __data[i] = new List<object>();
                __Edata[i] = new List<object>();
                __data2[i] = new List<object>();
                __Edata2[i] = new List<object>();
                __saving[i] = new List<object>();
            }


            string charts = "";

            i = -1;
            while (++i < 번호.Length)
            {
                if (res.Length > 0 && res[0][0]!="")
                {
                    #region 건물정보
                    string[][] Value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트명,주소,지역,지역구분,준공시기,연면적,건축면적,지상층수,지하층수,작성자회사,작성자,작성시기,프로젝트번호,프로젝트유형,건물용도");
                    if (Value.Length > 0)
                    {
                        __data[0].Add(new { idx = i, val = Value[0][0] }); //프로젝트명
                        __data[1].Add(new { idx = i, val = Value[0][1] }); //주소
                        __data[2].Add(new { idx = i, val = Value[0][2] }); //지역
                        __data[3].Add(new { idx = i, val = Value[0][3] }); //지역구분
                        __data[4].Add(new { idx = i, val = Value[0][4] }); //준공시기
                        __data[5].Add(new { idx = i, val = Program.UTIL.ToDoubleOrZero(Value[0][5]).ToString("0.00") }); //연면적
                        __data[6].Add(new { idx = i, val = Program.UTIL.ToDoubleOrZero(Value[0][6]).ToString("0.00") }); //건축면적
                        __data[7].Add(new { idx = i, val = Value[0][7] }); //지상층수
                        __data[8].Add(new { idx = i, val = Value[0][8] }); //지하층수
                        __data[9].Add(new { idx = i, val = Value[0][9] }); //작성자회사
                        __data[10].Add(new { idx = i, val = Value[0][10] }); //작성자
                        __data[11].Add(new { idx = i, val = Value[0][11] }); //작성시기      
                        __data[136].Add(new { idx = i, val = Value[0][12] }); //프로젝트번호
                        __data[137].Add(new { idx = i, val = Value[0][0] + " 검토보고서" }); //프로젝트 명칭 
                        __data[138].Add(new { idx = i, val = Value[0][13] }); //프로젝트유형
                        __data[139].Add(new { idx = i, val = Value[0][14] }); //건물용도   
                    }
                    ////////////////////////////////////////////////////////////////////
                    data.Add(new { cname = "projectName", data = __data[0] });
                    data.Add(new { cname = "buildinglocation", data = __data[1] });
                    data.Add(new { cname = "climate", data = __data[2] });
                    data.Add(new { cname = "bylawclimate", data = __data[3] });
                    data.Add(new { cname = "constructiondate", data = __data[4] });
                    data.Add(new { cname = "grossarea", data = __data[5] });
                    data.Add(new { cname = "buildingarea", data = __data[6] });
                    data.Add(new { cname = "aboveground", data = __data[7] });
                    data.Add(new { cname = "underground", data = __data[8] });
                    data.Add(new { cname = "reviewercompany", data = __data[9] });
                    data.Add(new { cname = "reviewername", data = __data[10] });
                    data.Add(new { cname = "reviewdate", data = __data[11] });
                    data.Add(new { cname = "projectnum", data = __data[136] });
                    data.Add(new { cname = "projectName2", data = __data[137] });
                    data.Add(new { cname = "projectType", data = __data[138] });
                    data.Add(new { cname = "buildingType", data = __data[139] });
                    #endregion
                    #region 요구량정보

                    // 단위면적당CO2  

                    string[][] 존정보 = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호, 일일급탕요구량,순바닥면적", "");
                    string[][] 존정보2 = Program.DB.getValue(res[0][0], "ZoneGeneral_Form", "존번호, 일일급탕요구량,순바닥면적", "");
                    //총순바닥면적 구하기
                    double 순바닥면적 = 0;
                    double 순바닥면적2 = 0;

                    for (int l = 0; l < 존정보.Length; l++)
                    {
                        순바닥면적 += Program.UTIL.ToDoubleOrZero(존정보[l][2]);
                    }
                    for (int l = 0; l < 존정보2.Length; l++)
                    {
                        순바닥면적2 += Program.UTIL.ToDoubleOrZero(존정보2[l][2]);
                    }
                    double[] 부문면적 = Calc_부문별면적(번호[i][0]);
                    double[] 부문면적2 = Calc_부문별면적(res[0][0]);
                    //요구량값 가져오기
                    double[] 난방요구량 = new double[12], 냉방요구량 = new double[12], 급탕요구량 = new double[12], 조명요구량 = new double[12], 공조요구량 = new double[12];
                    double[] 난방요구량2 = new double[12], 냉방요구량2 = new double[12], 급탕요구량2 = new double[12], 조명요구량2 = new double[12], 공조요구량2 = new double[12];
                    #region 리모델링 후 요구량
                    for (int mt = 0; mt < 12; mt++)
                    {
                        string[][] heat = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "Qb_mth", "난방_냉방 = '난방' and 월='" + (mt + 1).ToString() + "월'");
                        if (heat.Length > 0)
                        {
                            for (int h = 0; h < heat.Length; h++)
                            {
                                난방요구량[mt] += Program.UTIL.ToDoubleOrZero(heat[h][0]);
                            }
                        }
                        string[][] cool = Program.DB.getValue(DB.type.ProjDB, "Zone_52016_Result", "Qb_mth", "난방_냉방 = '냉방' and 월='" + (mt + 1).ToString() + "월'");
                        if (cool.Length > 0)
                        {
                            for (int h = 0; h < cool.Length; h++)
                            {
                                냉방요구량[mt] += Program.UTIL.ToDoubleOrZero(cool[h][0]);
                            }
                        }
                        string[][] hotw = Program.DB.getValue_SameCheck(DB.type.ProjDB, "Zone_52016_Result", "존번호, dwd_mth", "월='" + (mt + 1).ToString() + "월'");
                        if (hotw.Length > 0)
                        {
                            for (int aaa = 0; aaa < hotw.Length; aaa++)
                            {
                                for (int k = 0; k < 존정보.Length; k++)
                                {
                                    if (존정보[k][0] == hotw[aaa][0])
                                    {
                                        급탕요구량[mt] += Program.UTIL.ToDoubleOrZero(hotw[aaa][1]) * Program.UTIL.ToDoubleOrZero(존정보[k][1]);
                                    }
                                }
                            }
                        }

                        string[][] 요구량2 = Program.DB.getValue(DB.type.ProjDB, "Zone_LightResult", "Final_kWh", "월 ='" + (mt + 1).ToString() + "월'");
                        if (요구량2.Length > 0)
                        {
                            for (int h = 0; h < 요구량2.Length; h++)
                            {
                                조명요구량[mt] += Program.UTIL.ToDoubleOrZero(요구량2[h][0]);
                            }
                        }
                        string[][] 요구량3 = Program.DB.getValue(DB.type.ProjDB, "AHUSystem_Result", "공조요구량,순공조요구량", "월 ='" + (mt + 1).ToString() + "월'");
                        if (요구량3.Length > 0)
                        {
                            for (int h = 0; h < 요구량3.Length; h++)
                            {
                                공조요구량[mt] += Math.Max(0, Program.UTIL.ToDoubleOrZero(요구량3[h][0]) - Program.UTIL.ToDoubleOrZero(요구량3[h][1]));
                            }
                        }
                    }

                    double 난방요 = 0, 냉방요 = 0, 급탕요 = 0, 조명요 = 0, 공조요 = 0, 탄소배출량 = 0, 요구량합계 = 0;
                    for (int val = 0; val < 12; val++)
                    {
                        난방요 += 난방요구량[val];
                        냉방요 += 냉방요구량[val];
                        급탕요 += 급탕요구량[val];
                        조명요 += 조명요구량[val];
                        공조요 += 공조요구량[val];
                    }
                    요구량합계 = 면적당(난방요, 부문면적[0]) + 면적당(냉방요, 부문면적[1]) + 면적당(급탕요, 부문면적[2]) + 면적당(조명요, 부문면적[3]) + 면적당(공조요, 부문면적[4]);
                    #endregion

                    #region 리모델링 전 요구량
                    for (int mt = 0; mt < 12; mt++)
                    {
                        string[][] heat = Program.DB.getValue(res[0][0], "Zone_52016_Result", "Qb_mth", "난방_냉방 = '난방' and 월='" + (mt + 1).ToString() + "월'");
                        if (heat.Length > 0)
                        {
                            for (int h = 0; h < heat.Length; h++)
                            {
                                난방요구량2[mt] += Program.UTIL.ToDoubleOrZero(heat[h][0]);
                            }
                        }
                        string[][] cool = Program.DB.getValue(res[0][0], "Zone_52016_Result", "Qb_mth", "난방_냉방 = '냉방' and 월='" + (mt + 1).ToString() + "월'");
                        if (cool.Length > 0)
                        {
                            for (int h = 0; h < cool.Length; h++)
                            {
                                냉방요구량2[mt] += Program.UTIL.ToDoubleOrZero(cool[h][0]);
                            }
                        }
                        string[][] hotw = Program.DB.getValue_SameCheck(res[0][0], "Zone_52016_Result", "존번호, dwd_mth", "월='" + (mt + 1).ToString() + "월'");
                        if (hotw.Length > 0)
                        {
                            for (int aaa = 0; aaa < hotw.Length; aaa++)
                            {
                                for (int k = 0; k < 존정보2.Length; k++)
                                {
                                    if (존정보2[k][0] == hotw[aaa][0])
                                    {
                                        급탕요구량2[mt] += Program.UTIL.ToDoubleOrZero(hotw[aaa][1]) * Program.UTIL.ToDoubleOrZero(존정보2[k][1]);
                                    }
                                }
                            }
                        }

                        string[][] 요구량2 = Program.DB.getValue(res[0][0], "Zone_LightResult", "Final_kWh", "월 ='" + (mt + 1).ToString() + "월'");
                        if (요구량2.Length > 0)
                        {
                            for (int h = 0; h < 요구량2.Length; h++)
                            {
                                조명요구량2[mt] += Program.UTIL.ToDoubleOrZero(요구량2[h][0]);
                            }
                        }
                        string[][] 요구량3 = Program.DB.getValue(res[0][0], "AHUSystem_Result", "공조요구량,순공조요구량", "월 ='" + (mt + 1).ToString() + "월'");
                        if (요구량3.Length > 0)
                        {
                            for (int h = 0; h < 요구량3.Length; h++)
                            {
                                공조요구량2[mt] += Math.Max(0, Program.UTIL.ToDoubleOrZero(요구량3[h][0]) - Program.UTIL.ToDoubleOrZero(요구량3[h][1]));
                            }
                        }
                    }

                    double 난방요2 = 0, 냉방요2 = 0, 급탕요2 = 0, 조명요2 = 0, 공조요2 = 0, 탄소배출량2 = 0, 요구량합계2 = 0;
                    for (int val = 0; val < 12; val++)
                    {
                        난방요2 += 난방요구량2[val];
                        냉방요2 += 냉방요구량2[val];
                        급탕요2 += 급탕요구량2[val];
                        조명요2 += 조명요구량2[val];
                        공조요2 += 공조요구량2[val];
                    }
                    요구량합계2 = 면적당(난방요2, 부문면적2[0]) + 면적당(냉방요2, 부문면적2[1]) + 면적당(급탕요2, 부문면적2[2]) + 면적당(조명요2, 부문면적2[3]) + 면적당(공조요2, 부문면적2[4]);
                    #endregion


                    __data[140].Add(new { idx = i, val = 면적당(난방요, 부문면적[0]).ToString("0.0") }); //난방에너지요구량
                    __data[141].Add(new { idx = i, val = 면적당(냉방요, 부문면적[1]).ToString("0.0") }); //냉방에너지요구량
                    __data[142].Add(new { idx = i, val = 면적당(급탕요, 부문면적[2]).ToString("0.0") }); //급탕에너지요구량
                    __data[143].Add(new { idx = i, val = 면적당(조명요, 부문면적[3]).ToString("0.0") }); //조명에너지요구량
                    __data[144].Add(new { idx = i, val = 면적당(공조요, 부문면적[4]).ToString("0.0") }); //공조에너지요구량
                    __data[145].Add(new { idx = i, val = 순바닥면적.ToString("0.00") }); //순바닥면적
                    __data[146].Add(new { idx = i, val = 요구량합계.ToString("#,##0") }); //요구량합계


                    __data2[140].Add(new { idx = i, val = 면적당(난방요2, 부문면적2[0]).ToString("0.0") }); //난방에너지요구량
                    __data2[141].Add(new { idx = i, val = 면적당(냉방요2, 부문면적2[1]).ToString("0.0") }); //냉방에너지요구량
                    __data2[142].Add(new { idx = i, val = 면적당(급탕요2, 부문면적2[2]).ToString("0.0") }); //급탕에너지요구량
                    __data2[143].Add(new { idx = i, val = 면적당(조명요2, 부문면적2[3]).ToString("0.0") }); //조명에너지요구량
                    __data2[144].Add(new { idx = i, val = 면적당(공조요2, 부문면적2[4]).ToString("0.0") }); //공조에너지요구량
                    __data2[145].Add(new { idx = i, val = 순바닥면적2.ToString("0.00") }); //순바닥면적
                    __data2[146].Add(new { idx = i, val = 요구량합계2.ToString("#,##0") }); //요구량합계

                    data.Add(new { cname = "heatingneeds", data = __data[140] });
                    data.Add(new { cname = "coolingneeds", data = __data[141] });
                    data.Add(new { cname = "hotwaterneeds", data = __data[142] });
                    data.Add(new { cname = "lightneeds", data = __data[143] });
                    data.Add(new { cname = "ventneeds", data = __data[144] });
                    data.Add(new { cname = "energyarea", data = __data[145] });
                    data.Add(new { cname = "sumneeds", data = __data[146] });

                    data.Add(new { cname = "heatingneeds2", data = __data2[140] });
                    data.Add(new { cname = "coolingneeds2", data = __data2[141] });
                    data.Add(new { cname = "hotwaterneeds2", data = __data2[142] });
                    data.Add(new { cname = "lightneeds2", data = __data2[143] });
                    data.Add(new { cname = "ventneeds2", data = __data2[144] });
                    data.Add(new { cname = "energyarea2", data = __data2[145] });
                    data.Add(new { cname = "sumneeds2", data = __data2[146] });

                    #endregion

                    #region 외벽정보
                    {
                       // 리모델링후
                        Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='외벽'");
                        if (Value.Length > 0)
                        {
                            __Edata[0].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                            __Edata[1].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionWall AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata[2].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                            __Edata[3].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                            __Edata[4].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //외벽 유효 열관류율
                            __Edata[5].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //외벽 법규 열관류율
                            d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[6].Add(new { idx = i, val = sp }); //법규 열관류율                     
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "wall_count", data = __Edata[0] });
                        data.Add(new { cname = "wall_area", data = __Edata[2] }); ;
                        data.Add(new { cname = "wall_uvalue", data = __Edata[4] });
                        data.Add(new { cname = "wall_rulevalue", data = __Edata[5] });
                        data.Add(new { cname = "wall_rulevalue_point", data = __Edata[6] });
                    }
                    {
                        //리모델링전
                        Value = Program.DB.getValue_SameCheck(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='외벽'");
                        if (Value.Length > 0)
                        {
                            __Edata2[0].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                            __Edata2[1].Add(new { idx = i, val = Value.Length }); //외벽 유형 개수
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionWall AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata2[2].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                            __Edata2[3].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //외벽 면적
                            __Edata2[4].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //외벽 유효 열관류율
                            __Edata2[5].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //외벽 법규 열관류율                                        
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "wall_count2", data = __Edata2[0] });
                        data.Add(new { cname = "wall_area2", data = __Edata2[2] }); ;
                        data.Add(new { cname = "wall_uvalue2", data = __Edata2[4] });
                        data.Add(new { cname = "wall_rulevalue2", data = __Edata2[5] });
                    }

                    #endregion
                    #region 지붕정보
                    {
                        //리모델링 후 
                        Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='지붕'");
                        if (Value.Length > 0)
                        {
                            __Edata[7].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                            __Edata[8].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionRoof AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata[9].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                            __Edata[10].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                            __Edata[11].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //지붕 유효 열관류율
                            __Edata[12].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //지붕 법규 열관류율     
                            d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[13].Add(new { idx = i, val = sp }); //법규 열관류율                
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "roof_count", data = __Edata[7] });
                        data.Add(new { cname = "roof_area", data = __Edata[9] });
                        data.Add(new { cname = "roof_uvalue", data = __Edata[11] });
                        data.Add(new { cname = "roof_rulevalue", data = __Edata[12] });
                        data.Add(new { cname = "roof_rulevalue_point", data = __Edata[13] });
                    }
                    {
                        //리모델링 전 
                        Value = Program.DB.getValue_SameCheck(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='지붕'");
                        if (Value.Length > 0)
                        {
                            __Edata2[7].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                            __Edata2[8].Add(new { idx = i, val = Value.Length }); //지붕 유형 개수
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionRoof AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata2[9].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                            __Edata2[10].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //지붕 면적
                            __Edata2[11].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //지붕 유효 열관류율
                            __Edata2[12].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //지붕 법규 열관류율  
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "roof_count2", data = __Edata2[7] });
                        data.Add(new { cname = "roof_area2", data = __Edata2[9] });
                        data.Add(new { cname = "roof_uvalue2", data = __Edata2[11] });
                        data.Add(new { cname = "roof_rulevalue2", data = __Edata2[12] });
                    }
                    #endregion
                    #region 최하층바닥정보
                    {
                        //리모델링후
                        Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='최하층바닥'");
                        if (Value.Length > 0)
                        {
                            __Edata[14].Add(new { idx = i, val = Value.Length }); //바닥 유형 
                            __Edata[15].Add(new { idx = i, val = Value.Length }); //바닥 유형 개수
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionFloor AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata[16].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                            __Edata[17].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                            __Edata[18].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //바닥 유효 열관류율
                            __Edata[19].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //바닥 법규 열관류율  
                            d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[20].Add(new { idx = i, val = sp }); //법규 열관류율                   
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "floor_count", data = __Edata[14] });
                        data.Add(new { cname = "floor_area", data = __Edata[16] });
                        data.Add(new { cname = "floor_uvalue", data = __Edata[18] });
                        data.Add(new { cname = "floor_rulevalue", data = __Edata[19] });
                        data.Add(new { cname = "floor_rulevalue_point", data = __Edata[20] });
                    }
                    {
                        //리모델링전
                        Value = Program.DB.getValue_SameCheck(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='최하층바닥'");
                        if (Value.Length > 0)
                        {
                            __Edata2[14].Add(new { idx = i, val = Value.Length }); //바닥 유형 
                            __Edata2[15].Add(new { idx = i, val = Value.Length }); //바닥 유형 개수
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionFloor AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata2[16].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                            __Edata2[17].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //바닥 면적
                            __Edata2[18].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //바닥 유효 열관류율
                            __Edata2[19].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //바닥 법규 열관류율  
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "floor_count2", data = __Edata2[14] });
                        data.Add(new { cname = "floor_area2", data = __Edata2[16] });
                        data.Add(new { cname = "floor_uvalue2", data = __Edata2[18] });
                        data.Add(new { cname = "floor_rulevalue2", data = __Edata2[19] });
                    }
                    #endregion
                    #region 창호정보
                    {
                        //리모델링 후
                        Value = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='창호'");
                        if (Value.Length > 0)
                        {
                            __Edata[21].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                            __Edata[22].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.창호유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN SubWindow AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata[23].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                            __Edata[24].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                            __Edata[25].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //창호 유효 열관류율
                            __Edata[26].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //창호 법규 열관류율  
                            d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[27].Add(new { idx = i, val = sp }); //법규 열관류율               
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "win_count", data = __Edata[21] });
                        data.Add(new { cname = "win_area", data = __Edata[23] });
                        data.Add(new { cname = "win_uvalue", data = __Edata[25] });
                        data.Add(new { cname = "win_rulevalue", data = __Edata[26] });
                        data.Add(new { cname = "win_rulevalue_point", data = __Edata[27] });
                    }
                    {
                        //리모델링 전
                        Value = Program.DB.getValue(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='창호'");
                        if (Value.Length > 0)
                        {
                            __Edata2[21].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                            __Edata2[22].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.창호유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN SubWindow AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = Uvalue / Total_Area;
                            RuleValue = RuleValue / Total_Area;
                            __Edata2[23].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                            __Edata2[24].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //창호 면적
                            __Edata2[25].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //창호 유효 열관류율
                            __Edata2[26].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //창호 법규 열관류율  
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "win_count2", data = __Edata2[21] });
                        data.Add(new { cname = "win_area2", data = __Edata2[23] });
                        data.Add(new { cname = "win_uvalue2", data = __Edata2[25] });
                        data.Add(new { cname = "win_rulevalue2", data = __Edata2[26] });
                    }

                    #endregion
                    #region 커튼월창정보
                    {
                        //리모델링 후 
                        Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='커튼월창'");

                        __Edata[28].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                        __Edata[29].Add(new { idx = i, val = Value.Length }); //창호 유형 개수

                        double Total_Area_CW = 0, Uvalue_CW = 0, RuleValue_CW = 0;
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.유리부분유효열관류율,b.법규유리부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='유리부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.패널부분유효열관류율,b.법규패널부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='패널부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.출입문부분유효열관류율,b.법규출입문부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='출입문부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Uvalue_CW = double.IsNaN(Uvalue_CW / Total_Area_CW) ? 0 : Uvalue_CW / Total_Area_CW;
                        RuleValue_CW = double.IsNaN(RuleValue_CW / Total_Area_CW) ? 0 : RuleValue_CW / Total_Area_CW;
                        __Edata[30].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                        __Edata[31].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                        __Edata[32].Add(new { idx = i, val = Uvalue_CW.ToString("0.00") }); //커튼월창 유효 열관류율
                        __Edata[33].Add(new { idx = i, val = RuleValue_CW.ToString("0.00") }); //커튼월창 법규 열관류율 
                        d = RuleValue_CW / Uvalue_CW * 100; if (d >= 100) { d = 100; }
                        if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                        sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                        __Edata[34].Add(new { idx = i, val = sp }); //법규 열관류율   

                        data.Add(new { cname = "cw_count", data = __Edata[28] });
                        data.Add(new { cname = "cw_area", data = __Edata[30] });
                        data.Add(new { cname = "cw_uvalue", data = __Edata[32] });
                        data.Add(new { cname = "cw_rulevalue", data = __Edata[33] });
                        data.Add(new { cname = "cw_rulevalue_point", data = __Edata[34] });
                    }
                    {
                        //리모델링 전
                        Value = Program.DB.getValue_SameCheck(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='커튼월창'");

                        __Edata2[28].Add(new { idx = i, val = Value.Length }); //창호 유형 개수
                        __Edata2[29].Add(new { idx = i, val = Value.Length }); //창호 유형 개수

                        double Total_Area_CW = 0, Uvalue_CW = 0, RuleValue_CW = 0;
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.유리부분유효열관류율,b.법규유리부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='유리부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.패널부분유효열관류율,b.법규패널부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='패널부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.출입문부분유효열관류율,b.법규출입문부분열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionCW AS b ON a.구조체번호 = b.번호 where a.커튼월부위 ='출입문부분'");
                        for (int k = 0; k < Value.Length; k++)
                        {
                            if (Value.Length > 0)
                            {
                                Total_Area_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue_CW += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                        }
                        Uvalue_CW = double.IsNaN(Uvalue_CW / Total_Area_CW) ? 0 : Uvalue_CW / Total_Area_CW;
                        RuleValue_CW = double.IsNaN(RuleValue_CW / Total_Area_CW) ? 0 : RuleValue_CW / Total_Area_CW;
                        __Edata2[30].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                        __Edata2[31].Add(new { idx = i, val = Total_Area_CW.ToString("0.0") }); //커튼월창 면적
                        __Edata2[32].Add(new { idx = i, val = Uvalue_CW.ToString("0.00") }); //커튼월창 유효 열관류율
                        __Edata2[33].Add(new { idx = i, val = RuleValue_CW.ToString("0.00") }); //커튼월창 법규 열관류율 

                        data.Add(new { cname = "cw_count2", data = __Edata2[28] });
                        data.Add(new { cname = "cw_area2", data = __Edata2[30] });
                        data.Add(new { cname = "cw_uvalue2", data = __Edata2[32] });
                        data.Add(new { cname = "cw_rulevalue2", data = __Edata2[33] });
                    }
                    #endregion
                    #region 출입문정보
                    {
                        //리모델링후
                        Value = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "구조체번호", "외피유형='외부출입문'");
                        __Edata[35].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수
                        __Edata[36].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수

                        Value = Program.DB.querySQL(DB.type.ProjDB, "select a.면적,b.문유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionDoor AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = double.IsNaN(Uvalue / Total_Area) ? 0 : Uvalue / Total_Area;
                            RuleValue = double.IsNaN(RuleValue / Total_Area) ? 0 : RuleValue / Total_Area;
                            __Edata[37].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                            __Edata[38].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                            __Edata[39].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //출입문 유효 열관류율
                            __Edata[40].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //출입문 법규 열관류율   
                            d = RuleValue / Uvalue * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[41].Add(new { idx = i, val = sp }); //법규 열관류율     
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "door_count", data = __Edata[35] });
                        data.Add(new { cname = "door_area", data = __Edata[37] });
                        data.Add(new { cname = "door_uvalue", data = __Edata[39] });
                        data.Add(new { cname = "door_rulevalue", data = __Edata[40] });
                        data.Add(new { cname = "door_rulevalue_point", data = __Edata[41] });
                    }
                    {
                        //리모델링 전
                        Value = Program.DB.getValue(res[0][0], "ZoneEnvelope_3D", "구조체번호", "외피유형='외부출입문'");
                        __Edata2[35].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수
                        __Edata2[36].Add(new { idx = i, val = Value.Length }); //출입문 유형 개수

                        Value = Program.DB.querySQL(res[0][0], "select a.면적,b.문유효열관류율,b.법규열관류율 FROM ZoneEnvelope_3D AS a INNER JOIN ConstructionDoor AS b ON a.구조체번호 = b.번호");
                        if (Value.Length > 0)
                        {
                            double Total_Area = 0, Uvalue = 0, RuleValue = 0;
                            for (int k = 0; k < Value.Length; k++)
                            {
                                Total_Area += Program.UTIL.ToDoubleOrZero(Value[k][0]);
                                Uvalue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][1]);
                                RuleValue += Program.UTIL.ToDoubleOrZero(Value[k][0]) * Program.UTIL.ToDoubleOrZero(Value[k][2]);
                            }
                            Uvalue = double.IsNaN(Uvalue / Total_Area) ? 0 : Uvalue / Total_Area;
                            RuleValue = double.IsNaN(RuleValue / Total_Area) ? 0 : RuleValue / Total_Area;
                            __Edata2[37].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                            __Edata2[38].Add(new { idx = i, val = Total_Area.ToString("0.0") }); //출입문 면적
                            __Edata2[39].Add(new { idx = i, val = Uvalue.ToString("0.00") }); //출입문 유효 열관류율
                            __Edata2[40].Add(new { idx = i, val = RuleValue.ToString("0.00") }); //출입문 법규 열관류율  
                        }
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "door_count2", data = __Edata2[35] });
                        data.Add(new { cname = "door_area2", data = __Edata2[37] });
                        data.Add(new { cname = "door_uvalue2", data = __Edata2[39] });
                        data.Add(new { cname = "door_rulevalue2", data = __Edata2[40] });
                    }
                    #endregion
                    #region 기밀
                    {
                        //리모델링 후 
                        double n50 = 0;
                        string[][] nValue = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "n50");
                        if (nValue.Length > 0)
                        {
                            n50 = Program.UTIL.ToDoubleOrZero(nValue[0][0]);
                            __Edata[42].Add(new { idx = i, val = n50.ToString("0.00") }); //n50
                            __Edata[43].Add(new { idx = i, val = (0.6).ToString("0.00") }); //패시브하우스 n50
                        }
                        double CMH = 0;
                        double CMH_rule = 0;
                        double Volume = 0;
                        string[][] ZoneV = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적,천장고", "");
                        if (ZoneV.Length > 0)
                        {
                            for (int a = 0; a < ZoneV.Length; a++)
                            {
                                Volume += Program.UTIL.ToDoubleOrZero(ZoneV[a][0]) * Program.UTIL.ToDoubleOrZero(ZoneV[a][1]);
                            }
                            CMH = n50 * Volume;
                            CMH_rule = 0.6 * Volume;
                            __Edata[44].Add(new { idx = i, val = CMH.ToString("#,##0") });
                            __Edata[45].Add(new { idx = i, val = CMH_rule.ToString("#,##0") });
                        }
                        d = 0.6 / n50 * 100; if (d >= 100) { d = 100; }
                        if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                        sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                        __Edata[46].Add(new { idx = i, val = sp }); // 패시브 0.6회
                        data.Add(new { cname = "n50", data = __Edata[42] });
                        data.Add(new { cname = "n50_rule", data = __Edata[43] });
                        data.Add(new { cname = "cmh", data = __Edata[44] });
                        data.Add(new { cname = "cmh_rule", data = __Edata[45] });
                        data.Add(new { cname = "n50_rulevalue_point", data = __Edata[46] });
                    }
                    {
                        //리모델링 전 
                        double n50 = 0;
                        string[][] nValue = Program.DB.getValue(res[0][0], "BuildingGeneral", "n50");
                        if (nValue.Length > 0)
                        {
                            n50 = Program.UTIL.ToDoubleOrZero(nValue[0][0]);
                            __Edata2[42].Add(new { idx = i, val = n50.ToString("0.00") }); //n50
                            __Edata2[43].Add(new { idx = i, val = (0.6).ToString("0.00") }); //패시브하우스 n50
                        }
                        double CMH = 0;
                        double CMH_rule = 0;
                        double Volume = 0;
                        string[][] ZoneV = Program.DB.getValue(res[0][0], "ZoneGeneral_Form", "순바닥면적,천장고", "");
                        if (ZoneV.Length > 0)
                        {
                            for (int a = 0; a < ZoneV.Length; a++)
                            {
                                Volume += Program.UTIL.ToDoubleOrZero(ZoneV[a][0]) * Program.UTIL.ToDoubleOrZero(ZoneV[a][1]);
                            }
                            CMH = n50 * Volume;
                            CMH_rule = 0.6 * Volume;
                            __Edata2[44].Add(new { idx = i, val = CMH.ToString("#,##0") });
                            __Edata2[45].Add(new { idx = i, val = CMH_rule.ToString("#,##0") });
                        }
                        data.Add(new { cname = "n502", data = __Edata2[42] });
                        data.Add(new { cname = "n50_rule2", data = __Edata2[43] });
                        data.Add(new { cname = "cmh2", data = __Edata2[44] });
                        data.Add(new { cname = "cmh_rule2", data = __Edata2[45] });
                    }
                    #endregion
                    #region 열교
                    {
                        //리모델링 후 
                        double utb = 0, area_wall = 0, area_roof = 0, area_floor = 0, area_sum = 0;
                        string[][] tValue = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "외벽dUtb,지붕dUtb,바닥dUtb");
                        if (tValue.Length > 0)
                        {
                            string[][] ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='외벽'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][0]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='지붕'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][1]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='최하층바닥'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][2]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            utb = utb / area_sum;
                            __Edata[47].Add(new { idx = i, val = utb.ToString("0.00") });
                            __Edata[48].Add(new { idx = i, val = (0.1).ToString("0.00") });
                        }
                        d = 0.1 / utb * 100; if (d >= 100) { d = 100; }
                        if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                        else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                        sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                        __Edata[49].Add(new { idx = i, val = sp }); //0.1 W/m2k
                        Value = Program.DB.getValue(DB.type.ProjDB, "ThermalBridge_3D", "Sum(열교길이)");
                        data.Add(new { cname = "tb_length", data = new[] { new { idx = i, val = Program.UTIL.doubleComa(Value.Length > 0 ? Value[0][0] : "0", 1) } } });
                        data.Add(new { cname = "utb", data = __Edata[47] });
                        data.Add(new { cname = "utb_rule", data = __Edata[48] });
                        data.Add(new { cname = "utb_rulevalue_point", data = __Edata[49] });
                    }
                    {
                        //리모델링 전 
                        double utb = 0, area_wall = 0, area_roof = 0, area_floor = 0, area_sum = 0;
                        string[][] tValue = Program.DB.getValue(res[0][0], "BuildingGeneral", "외벽dUtb,지붕dUtb,바닥dUtb");
                        if (tValue.Length > 0)
                        {
                            string[][] ZoneE = Program.DB.getValue(res[0][0], "ZoneEnvelope_3D", "Sum(면적)", "외피유형='외벽'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][0]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            ZoneE = Program.DB.getValue(res[0][0], "ZoneEnvelope_3D", "Sum(면적)", "외피유형='지붕'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][1]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            ZoneE = Program.DB.getValue(res[0][0], "ZoneEnvelope_3D", "Sum(면적)", "외피유형='최하층바닥'");
                            if (ZoneE.Length > 0)
                            {
                                utb += Program.UTIL.ToDoubleOrZero(tValue[0][2]) * Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                                area_sum += Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                            utb = utb / area_sum;
                            __Edata2[47].Add(new { idx = i, val = utb.ToString("0.00") });
                            __Edata2[48].Add(new { idx = i, val = (0.1).ToString("0.00") });
                        }
                        Value = Program.DB.getValue(res[0][0], "ThermalBridge_3D", "Sum(열교길이)");
                        data.Add(new { cname = "tb_length2", data = new[] { new { idx = i, val = Program.UTIL.doubleComa(Value.Length > 0 ? Value[0][0] : "0", 1) } } });
                        data.Add(new { cname = "utb2", data = __Edata2[47] });
                        data.Add(new { cname = "utb_rule2", data = __Edata2[48] });
                    }

                    #endregion
                    #region 난방설비
                    {
                        //리모델링 후
                        string[][] Hvalue = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러종류,외기히트펌프번호,흡수식온수기번호,지역난방번호,태양열번호,지열히트펌프번호,지하수히트펌프번호", "");
                        string[][] count_ = Program.DB.getValue(DB.type.ProjDB, "HeatingSystem_Form", "번호,명칭,주요설비,보일러대수,외기히트펌프대수,흡수식온수기대수,지역난방번호,모듈개수,지열히트펌프대수,지하수히트펌프대수", "");
                        if (Hvalue.Length > 0 && count_.Length > 0)
                        {
                            double power = 0, power_tot = 0, eta = 0, eta_rule = 0; string unit = "W/W";
                            string[][] SystemValue;
                            for (int a = 0; a < Hvalue.Length; a++)
                            {
                                //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                                if (Hvalue[a][2] == "보일러")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Hvalue[a][3] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? 90 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? "%" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "외기 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][4] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "흡수식온수기")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "난방용량,난방성능", "번호 ='" + Hvalue[a][5] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? 1.2 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지역난방")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Hvalue[a][6] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지열 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][8] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지하수 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][9] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? "W/W" : unit;
                                    }
                                }
                            }
                            __Edata[50].Add(new { idx = i, val = Hvalue.Length }); //개수
                            __Edata[51].Add(new { idx = i, val = Hvalue.Length }); //개수
                            __Edata[52].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[53].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[54].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata[55].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            __Edata[56].Add(new { idx = i, val = unit }); //효율 단위
                            __Edata[57].Add(new { idx = i, val = unit }); //권장효율 단위
                            d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[58].Add(new { idx = i, val = sp });

                            data.Add(new { cname = "h_count", data = __Edata[50] });
                            data.Add(new { cname = "h_power", data = __Edata[52] });
                            data.Add(new { cname = "h_eta", data = __Edata[54] });
                            data.Add(new { cname = "h_eta_rule", data = __Edata[55] });
                            data.Add(new { cname = "h_unit", data = __Edata[56] });
                            data.Add(new { cname = "h_point", data = __Edata[58] });
                        }
                    }
                    {
                        //리모델링 전
                        string[][] Hvalue = Program.DB.getValue(res[0][0], "HeatingSystem_Form", "번호,명칭,주요설비,보일러종류,외기히트펌프번호,흡수식온수기번호,지역난방번호,태양열번호,지열히트펌프번호,지하수히트펌프번호", "");
                        string[][] count_ = Program.DB.getValue(res[0][0], "HeatingSystem_Form", "번호,명칭,주요설비,보일러대수,외기히트펌프대수,흡수식온수기대수,지역난방번호,모듈개수,지열히트펌프대수,지하수히트펌프대수", "");
                        if (Hvalue.Length > 0 && count_.Length > 0)
                        {
                            double power = 0, power_tot = 0, eta = 0, eta_rule = 0; string unit = "W/W";
                            string[][] SystemValue;
                            for (int a = 0; a < Hvalue.Length; a++)
                            {
                                //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                                if (Hvalue[a][2] == "보일러")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Hvalue[a][3] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? 90 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][3]) ? "%" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "외기 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_AirHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][4] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][4]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "흡수식온수기")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_ABS", "난방용량,난방성능", "번호 ='" + Hvalue[a][5] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? 1.2 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][5]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지역난방")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Hvalue[a][6] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지열 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][8] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][8]) ? "W/W" : unit;
                                    }
                                }
                                else if (Hvalue[a][2] == "지하수 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_GroundWHP", "난방정격용량,난방정격COP", "번호 ='" + Hvalue[a][9] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count_[a][9]) ? "W/W" : unit;
                                    }
                                }
                            }
                            __Edata2[50].Add(new { idx = i, val = Hvalue.Length }); //개수
                            __Edata2[51].Add(new { idx = i, val = Hvalue.Length }); //개수
                            __Edata2[52].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[53].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[54].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata2[55].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            __Edata2[56].Add(new { idx = i, val = unit }); //효율 단위
                            __Edata2[57].Add(new { idx = i, val = unit }); //권장효율 단위


                            data.Add(new { cname = "h_count2", data = __Edata2[50] });
                            data.Add(new { cname = "h_power2", data = __Edata2[52] });
                            data.Add(new { cname = "h_eta2", data = __Edata2[54] });
                            data.Add(new { cname = "h_eta_rule2", data = __Edata2[55] });
                            data.Add(new { cname = "h_unit2", data = __Edata2[56] });

                        }
                    }
                    #endregion
                    #region 급탕설비
                    {
                        //리모델링 후
                        string[][] Dvalue = Program.DB.getValue(DB.type.ProjDB, "DHWSystem_Form", "번호,명칭,주요설비,보일러종류,히트펌프번호,지역난방번호", "");
                        string[][] count__ = Program.DB.getValue(DB.type.ProjDB, "DHWSystem_Form", "번호,명칭,주요설비,보일러대수,히트펌프대수,지역난방번호", "");
                        if (Dvalue.Length > 0 && count__.Length > 0)
                        {
                            double power = 0, power_tot = 0, eta = 0, eta_rule = 0; string unit = "W/W";
                            string[][] SystemValue;
                            for (int a = 0; a < Dvalue.Length; a++)
                            {
                                //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                                if (Dvalue[a][2] == "보일러")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Dvalue[a][3] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? 90 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? "%" : unit;
                                    }
                                }
                                else if (Dvalue[a][2] == "외기 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DHWHP", "급탕정격용량,급탕정격COP", "번호 ='" + Dvalue[a][4] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? "W/W" : unit;
                                    }
                                }
                                else if (Dvalue[a][2] == "지역난방")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Dvalue[a][5] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                                    }
                                }
                            }
                            __Edata[60].Add(new { idx = i, val = Dvalue.Length }); //개수
                            __Edata[61].Add(new { idx = i, val = Dvalue.Length }); //개수
                            __Edata[62].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[63].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[64].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata[65].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            __Edata[66].Add(new { idx = i, val = unit }); //효율 단위
                            __Edata[67].Add(new { idx = i, val = unit }); //권장효율 단위
                            d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[68].Add(new { idx = i, val = sp });

                            data.Add(new { cname = "w_count", data = __Edata[60] });
                            data.Add(new { cname = "w_power", data = __Edata[62] });
                            data.Add(new { cname = "w_eta", data = __Edata[64] });
                            data.Add(new { cname = "w_eta_rule", data = __Edata[65] });
                            data.Add(new { cname = "w_unit", data = __Edata[66] });
                            data.Add(new { cname = "w_point", data = __Edata[68] });
                        }
                    }
                    {
                        //리모델링 전
                        string[][] Dvalue = Program.DB.getValue(res[0][0], "DHWSystem_Form", "번호,명칭,주요설비,보일러종류,히트펌프번호,지역난방번호", "");
                        string[][] count__ = Program.DB.getValue(res[0][0], "DHWSystem_Form", "번호,명칭,주요설비,보일러대수,히트펌프대수,지역난방번호", "");
                        if (Dvalue.Length > 0 && count__.Length > 0)
                        {
                            double power = 0, power_tot = 0, eta = 0, eta_rule = 0; string unit = "W/W";
                            string[][] SystemValue;
                            for (int a = 0; a < Dvalue.Length; a++)
                            {
                                //"보일러", "외기 히트펌프", "지열 히트펌프", "지하수 히트펌프", "태양열 융합 히트펌프", "흡수식온수기", "지역난방", "태양열시스템" 
                                if (Dvalue[a][2] == "보일러")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_Boiler", "용량,전부하효율", "번호 ='" + Dvalue[a][3] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? 90 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][3]) ? "%" : unit;
                                    }
                                }
                                else if (Dvalue[a][2] == "외기 히트펌프")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DHWHP", "급탕정격용량,급탕정격COP", "번호 ='" + Dvalue[a][4] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? Program.UTIL.ToDoubleOrZero(SystemValue[0][1]) : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? 3.8 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) * Program.UTIL.ToDoubleOrZero(count__[a][4]) ? "W/W" : unit;
                                    }
                                }
                                else if (Dvalue[a][2] == "지역난방")
                                {
                                    SystemValue = Program.DB.getValue(DB.type.ProjDB, "User_DH", "용량", "번호 ='" + Dvalue[a][5] + "'");
                                    if (SystemValue.Length > 0)
                                    {
                                        power_tot += Program.UTIL.ToDoubleOrZero(SystemValue[0][0]);
                                        power = Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) > power ? Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) : power;
                                        eta = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta;
                                        eta_rule = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? 100 : eta_rule;
                                        unit = power == Program.UTIL.ToDoubleOrZero(SystemValue[0][0]) ? "%" : unit;
                                    }
                                }
                            }
                            __Edata2[60].Add(new { idx = i, val = Dvalue.Length }); //개수
                            __Edata2[61].Add(new { idx = i, val = Dvalue.Length }); //개수
                            __Edata2[62].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[63].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[64].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata2[65].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            __Edata2[66].Add(new { idx = i, val = unit }); //효율 단위
                            __Edata2[67].Add(new { idx = i, val = unit }); //권장효율 단위

                            data.Add(new { cname = "w_count2", data = __Edata2[60] });
                            data.Add(new { cname = "w_power2", data = __Edata2[62] });
                            data.Add(new { cname = "w_eta2", data = __Edata2[64] });
                            data.Add(new { cname = "w_eta_rule2", data = __Edata2[65] });
                            data.Add(new { cname = "w_unit2", data = __Edata2[66] });
                        }
                    }
                    #endregion
                    #region 냉방설비
                    {
                        // 리모델링 후 
                        string[][] Cvalue = Program.DB.getValue(DB.type.ProjDB, "CoolingSystem_Form", "냉방출력,냉방성능", "");
                        if (Cvalue.Length > 0)
                        {
                            double power_tot = 0, power_max = 0, eta = 0, eta_rule = 3.4;
                            for (int a = 0; a < Cvalue.Length; a++)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(Cvalue[a][0]);
                                power_max = power_max < Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][0]) : power_max;
                                eta = power_max == Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][1]) : eta;
                            }
                            __Edata[70].Add(new { idx = i, val = Cvalue.Length }); //개수
                            __Edata[71].Add(new { idx = i, val = Cvalue.Length }); //개수
                            __Edata[72].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[73].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata[74].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata[75].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            d = eta / eta_rule * 100; if (d >= 100) { d = 100; }
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[76].Add(new { idx = i, val = sp });
                            data.Add(new { cname = "c_count", data = __Edata[70] });
                            data.Add(new { cname = "c_power", data = __Edata[72] });
                            data.Add(new { cname = "c_eta", data = __Edata[74] });
                            data.Add(new { cname = "c_eta_rule", data = __Edata[75] });
                            data.Add(new { cname = "c_point", data = __Edata[76] });
                        }
                    }
                    {
                        // 리모델링 전 
                        string[][] Cvalue = Program.DB.getValue(res[0][0], "CoolingSystem_Form", "냉방출력,냉방성능", "");
                        if (Cvalue.Length > 0)
                        {
                            double power_tot = 0, power_max = 0, eta = 0, eta_rule = 3.4;
                            for (int a = 0; a < Cvalue.Length; a++)
                            {
                                power_tot += Program.UTIL.ToDoubleOrZero(Cvalue[a][0]);
                                power_max = power_max < Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][0]) : power_max;
                                eta = power_max == Program.UTIL.ToDoubleOrZero(Cvalue[a][0]) ? Program.UTIL.ToDoubleOrZero(Cvalue[0][1]) : eta;
                            }
                            __Edata2[70].Add(new { idx = i, val = Cvalue.Length }); //개수
                            __Edata2[71].Add(new { idx = i, val = Cvalue.Length }); //개수
                            __Edata2[72].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[73].Add(new { idx = i, val = power_tot.ToString("0.0") }); //용량
                            __Edata2[74].Add(new { idx = i, val = eta.ToString("0.0") }); //효율
                            __Edata2[75].Add(new { idx = i, val = eta_rule.ToString("0.0") }); //권장효율
                            data.Add(new { cname = "c_count2", data = __Edata2[70] });
                            data.Add(new { cname = "c_power2", data = __Edata2[72] });
                            data.Add(new { cname = "c_eta2", data = __Edata2[74] });
                            data.Add(new { cname = "c_eta_rule2", data = __Edata2[75] });
                        }
                    }
                    #endregion
                    #region 조명정보   
                    { 
                        //리모델링 후 
                    string light_count; double light_density = 0; double light_eta_avg = 0; double light_eta_rule = 0; double light_point = 0; double light_area = 0; double light_density_area = 0;
                    Value = Program.DB.getValue_SameCheck(DB.type.ProjDB, "ZoneLighting_form", "조명번호");
                        if (Value.Length > 0)
                        {
                            light_count = "-";
                            for (int a = 0; a < Value.Length; a++)
                            {
                                string[][] 조명존 = Program.DB.querySQL(DB.type.ProjDB, "Select a.번호,a.순바닥면적,a.조명밀도,a.등기구명칭,a.광효율,a.자연채광유형,b.기존존 From ZoneLighting_form as a Inner Join ZoneGeneral_Form as b on a.번호 =b.존번호 where a.조명번호='" + Value[a][0] + "'");
                                if (조명존.Length > 0)
                                {
                                    for (int aa = 0; aa < 조명존.Length; aa++)
                                    {
                                        light_area = Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                        light_density += Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][2]);
                                        light_density_area += Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                        light_eta_avg = Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][4]);
                                    }
                                }
                            }
                            light_density = light_density_area > 0 ? light_density / light_density_area : 0;
                            light_eta_avg = light_eta_avg / light_area;
                            light_eta_rule = 70;
                            light_point = Math.Min(100, light_eta_avg / light_eta_rule * 100);
                            __Edata[80].Add(new { idx = i, val = light_count }); //개수 
                            __Edata[81].Add(new { idx = i, val = light_count }); //개수 
                            __Edata[82].Add(new { idx = i, val = light_density.ToString("0.0") }); //용량
                            __Edata[83].Add(new { idx = i, val = light_density.ToString("0.0") }); //용량
                            __Edata[84].Add(new { idx = i, val = light_eta_avg.ToString("0") }); //성능
                            __Edata[85].Add(new { idx = i, val = light_eta_rule.ToString("0") }); //권장 성능                
                            d = light_point;
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[86].Add(new { idx = i, val = sp }); //성능점수       
                            data.Add(new { cname = "l_count", data = __Edata[80] });
                            data.Add(new { cname = "l_power", data = __Edata[82] });;
                            data.Add(new { cname = "l_eta", data = __Edata[84] });
                            data.Add(new { cname = "l_eta_rule", data = __Edata[85] });
                            data.Add(new { cname = "l_point", data = __Edata[86] });
                        }
                    }
                    {
                        //리모델링 전 
                        string light_count; double light_density = 0; double light_eta_avg = 0; double light_eta_rule = 0; double light_point = 0; double light_area = 0; double light_density_area = 0;
                        Value = Program.DB.getValue_SameCheck(res[0][0], "ZoneLighting_form", "조명번호");
                        if (Value.Length > 0)
                        {
                            light_count = "-";
                            for (int a = 0; a < Value.Length; a++)
                            {
                                string[][] 조명존 = Program.DB.querySQL(res[0][0], "Select a.번호,a.순바닥면적,a.조명밀도,a.등기구명칭,a.광효율,a.자연채광유형,b.기존존 From ZoneLighting_form as a Inner Join ZoneGeneral_Form as b on a.번호 =b.존번호 where a.조명번호='" + Value[a][0] + "'");
                                if (조명존.Length > 0)
                                {
                                    for (int aa = 0; aa < 조명존.Length; aa++)
                                    {
                                        light_area = Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                        light_density += Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][2]);
                                        light_density_area += Program.UTIL.ToDoubleOrZero(조명존[aa][1]);
                                        light_eta_avg = Program.UTIL.ToDoubleOrZero(조명존[aa][1]) * Program.UTIL.ToDoubleOrZero(조명존[aa][4]);
                                    }
                                }
                            }
                            light_density = light_density_area > 0 ? light_density / light_density_area : 0;
                            light_eta_avg = light_eta_avg / light_area;
                            light_eta_rule = 70;
                            light_point = Math.Min(100, light_eta_avg / light_eta_rule * 100);
                            __Edata2[80].Add(new { idx = i, val = light_count }); //개수 
                            __Edata2[81].Add(new { idx = i, val = light_count }); //개수 
                            __Edata2[82].Add(new { idx = i, val = light_density.ToString("0.0") }); //용량
                            __Edata2[83].Add(new { idx = i, val = light_density.ToString("0.0") }); //용량
                            __Edata2[84].Add(new { idx = i, val = light_eta_avg.ToString("0") }); //성능
                            __Edata2[85].Add(new { idx = i, val = light_eta_rule.ToString("0") }); //권장 성능  
                            data.Add(new { cname = "l_count2", data = __Edata2[80] });
                            data.Add(new { cname = "l_power2", data = __Edata2[82] }); ;
                            data.Add(new { cname = "l_eta2", data = __Edata2[84] });
                            data.Add(new { cname = "l_eta_rule2", data = __Edata2[85] });
                        }
                    }

                    #endregion
                    #region 태양광정보 
                    {
                        //리모델링 후
                        double pv_count = 0; double pv_power = 0; double pv_eta_avg = 0; string pv_eta_rule = "-"; double pv_point = 0;
                        Value = Program.DB.querySQL(DB.type.ProjDB, "Select a.번호,a.명칭,a.모듈번호,a.개수,a.개수,a.용량,a.면적,b.CELLTYPE,b.Kpk From PV_Form as a inner Join User_PV as b on a.모듈번호=b.번호");
                        if (Value.Length > 0)
                        {

                            for (int a = 0; a < Value.Length; a++)
                            {
                                pv_count += Program.UTIL.ToDoubleOrZero(Value[a][3]);
                                pv_power += Program.UTIL.ToDoubleOrZero(Value[a][5]);
                                pv_eta_avg += Program.UTIL.ToDoubleOrZero(Value[a][8]) * Program.UTIL.ToDoubleOrZero(Value[a][5]) * 100;
                            }
                            pv_eta_avg = pv_eta_avg / pv_power;
                            pv_point = 100;
                            __Edata[90].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                            __Edata[91].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                            __Edata[92].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                            __Edata[93].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                            __Edata[94].Add(new { idx = i, val = pv_eta_avg.ToString("0.0") }); //성능
                            __Edata[95].Add(new { idx = i, val = pv_eta_rule.ToString() }); //권장 성능                
                            d = pv_point;
                            if (d >= 100) { sp = "<div class='cls-sparkline-blue' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else if (d <= 30) { sp = "<div class='cls-sparkline-red' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }//성능 수준 중 가장 큰 값을을 100로 가정, 235는 픽셀 최대 크기
                            else { sp = "<div class='cls-sparkline' style='width:" + (int)((d * 205) / 100) + "px'></div>"; }
                            sp += "<div class='cls-sparkline-text'>" + d.ToString("0") + " 점</div>";
                            __Edata[96].Add(new { idx = i, val = sp }); //성능점수    
                        }
                        data.Add(new { cname = "pv_count", data = __Edata[90] });
                        data.Add(new { cname = "pv_power", data = __Edata[92] });
                        data.Add(new { cname = "pv_eta_avg", data = __Edata[94] });
                        data.Add(new { cname = "pv_eta_rule", data = __Edata[95] });
                        data.Add(new { cname = "pv_point", data = __Edata[96] });
                    }

                    {
                        //리모델링 전
                        double pv_count = 0; double pv_power = 0; double pv_eta_avg = 0; string pv_eta_rule = "-"; double pv_point = 0;
                        Value = Program.DB.querySQL(res[0][0], "Select a.번호,a.명칭,a.모듈번호,a.개수,a.개수,a.용량,a.면적,b.CELLTYPE,b.Kpk From PV_Form as a inner Join User_PV as b on a.모듈번호=b.번호");
                        if (Value.Length > 0)
                        {

                            for (int a = 0; a < Value.Length; a++)
                            {
                                pv_count += Program.UTIL.ToDoubleOrZero(Value[a][3]);
                                pv_power += Program.UTIL.ToDoubleOrZero(Value[a][5]);
                                pv_eta_avg += Program.UTIL.ToDoubleOrZero(Value[a][8]) * Program.UTIL.ToDoubleOrZero(Value[a][5]) * 100;
                            }
                            pv_eta_avg = pv_eta_avg / pv_power;
                            pv_point = 100;
                            __Edata2[90].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                            __Edata2[91].Add(new { idx = i, val = pv_count.ToString("0") }); //개수 
                            __Edata2[92].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                            __Edata2[93].Add(new { idx = i, val = pv_power.ToString("0.0") }); //용량
                            __Edata2[94].Add(new { idx = i, val = pv_eta_avg.ToString("0.0") }); //성능
                            __Edata2[95].Add(new { idx = i, val = pv_eta_rule.ToString() }); //권장 성능   
                        }
                        data.Add(new { cname = "pv_count2", data = __Edata2[90] });
                        data.Add(new { cname = "pv_power2", data = __Edata2[92] });
                        data.Add(new { cname = "pv_eta_avg2", data = __Edata2[94] });
                        data.Add(new { cname = "pv_eta_rule2", data = __Edata2[95] });
                    }
                    #endregion

                    #region 공조정보
                    {
                        //리모델링 후
                        double AHU_volume = 0, AHU_recovery_volume = 0, AHU_eta = 0;
                        bool AHU_eta_missing = false;
                        Value = Program.DB.querySQL(DB.type.ProjDB, "Select b.급기풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_AHU as b on a.번호=b.번호 Where a.유형='공조기' Union All Select b.팬풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_HRV as b on a.번호=b.번호 Where a.유형='열회수기'");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            double volume = Program.UTIL.ToDoubleOrZero(Value[a][0]);
                            if (volume <= 0) { continue; }
                            AHU_volume += volume;
                            if (string.IsNullOrEmpty(Value[a][2]) || Value[a][2] == "없음") { continue; }
                            double efficiency;
                            if (!double.TryParse(Value[a][1], out efficiency)) { AHU_eta_missing = true; continue; }
                            AHU_recovery_volume += volume;
                            AHU_eta += volume * efficiency;
                        }
                        __Edata[204].Add(new { idx = i, val = AHU_volume > 0 ? AHU_volume.ToString("#,##0") : "-" });
                        __Edata[205].Add(new { idx = i, val = AHU_recovery_volume > 0 && !AHU_eta_missing ? (AHU_eta / AHU_recovery_volume).ToString("0.0") : "-" });
                        data.Add(new { cname = "ahu_volume", data = __Edata[204] });
                        data.Add(new { cname = "ahu_eta", data = __Edata[205] });
                    }
                    {
                        //리모델링 전
                        double AHU_volume = 0, AHU_recovery_volume = 0, AHU_eta = 0;
                        bool AHU_eta_missing = false;
                        Value = Program.DB.querySQL(res[0][0], "Select b.급기풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_AHU as b on a.번호=b.번호 Where a.유형='공조기' Union All Select b.팬풍량,b.온도교환효율_난방,b.열회수유형 From AHUSystem_Form as a Inner Join User_HRV as b on a.번호=b.번호 Where a.유형='열회수기'");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            double volume = Program.UTIL.ToDoubleOrZero(Value[a][0]);
                            if (volume <= 0) { continue; }
                            AHU_volume += volume;
                            if (string.IsNullOrEmpty(Value[a][2]) || Value[a][2] == "없음") { continue; }
                            double efficiency;
                            if (!double.TryParse(Value[a][1], out efficiency)) { AHU_eta_missing = true; continue; }
                            AHU_recovery_volume += volume;
                            AHU_eta += volume * efficiency;
                        }
                        __Edata2[204].Add(new { idx = i, val = AHU_volume > 0 ? AHU_volume.ToString("#,##0.0") : "-" });
                        __Edata2[205].Add(new { idx = i, val = AHU_recovery_volume > 0 && !AHU_eta_missing ? (AHU_eta / AHU_recovery_volume).ToString("0.0") : "-" });
                        data.Add(new { cname = "ahu_volume2", data = __Edata2[204] });
                        data.Add(new { cname = "ahu_eta2", data = __Edata2[205] });
                    }
                    #endregion
                    #region 풍력정보
                    {
                        //리모델링 후
                        double WP_power = 0;
                        Value = Program.DB.querySQL(DB.type.ProjDB, "Select a.설치대수,b.정격출력 From WindPower_Form as a Inner Join User_WP as b on a.풍력=b.번호");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            WP_power += Program.UTIL.ToDoubleOrZero(Value[a][0]) * Program.UTIL.ToDoubleOrZero(Value[a][1]) / 1000;
                        }
                        __Edata[201].Add(new { idx = i, val = WP_power > 0 ? WP_power.ToString("#,##0.0") : "-" });
                        __Edata[203].Add(new { idx = i, val = "-" });
                        data.Add(new { cname = "wp_power", data = __Edata[201] });
                        data.Add(new { cname = "wp_eta", data = __Edata[203] });
                    }
                    {
                        //리모델링 전
                        double WP_power = 0;
                        Value = Program.DB.querySQL(res[0][0], "Select a.설치대수,b.정격출력 From WindPower_Form as a Inner Join User_WP as b on a.풍력=b.번호");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            WP_power += Program.UTIL.ToDoubleOrZero(Value[a][0]) * Program.UTIL.ToDoubleOrZero(Value[a][1]) / 1000;
                        }
                        __Edata2[201].Add(new { idx = i, val = WP_power > 0 ? WP_power.ToString("#,##0.0") : "-" });
                        __Edata2[203].Add(new { idx = i, val = "-" });
                        data.Add(new { cname = "wp_power2", data = __Edata2[201] });
                        data.Add(new { cname = "wp_eta2", data = __Edata2[203] });
                    }
                    #endregion
                    #region 연료전지정보
                    {
                        //리모델링 후
                        double FC_power = 0, FC_fuel = 0;
                        bool FC_eta_missing = false;
                        ArrayList FC_Num = new ArrayList();
                        // 기존 계산 순서대로 난방을 먼저 읽고 공유 급탕 설비는 중복 집계하지 않는다.
                        Value = Program.DB.querySQL(DB.type.ProjDB, "Select 연료전지번호,연료전지대수 From HeatingSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지' Union All Select 연료전지번호,연료전지대수 From DHWSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지'");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            string[] FC_numbers = Value[a][0].Split('+');
                            string[] FC_counts = Value[a][1].Split('+');
                            for (int fcIndex = 0; fcIndex < FC_numbers.Length && fcIndex < FC_counts.Length; fcIndex++)
                            {
                                if (string.IsNullOrEmpty(FC_numbers[fcIndex]) || FC_Num.Contains(FC_numbers[fcIndex])) { continue; }
                                FC_Num.Add(FC_numbers[fcIndex]);
                                string[][] FCValue = Program.DB.getValue(DB.type.ProjDB, "User_FC", "전기출력,전기효율", "번호='" + FC_numbers[fcIndex].Replace("'", "''") + "'");
                                if (FCValue.Length == 0) { continue; }
                                double power = Program.UTIL.ToDoubleOrZero(FCValue[0][0]) * Program.UTIL.ToDoubleOrZero(FC_counts[fcIndex]);
                                if (power <= 0) { continue; }
                                FC_power += power;
                                double eta = Program.UTIL.ToDoubleOrZero(FCValue[0][1]);
                                if (eta <= 0) { FC_eta_missing = true; continue; }
                                FC_fuel += power / (eta / 100);
                            }
                        }
                        __Edata[200].Add(new { idx = i, val = FC_power > 0 ? FC_power.ToString("#,##0.0") : "-" });
                        __Edata[202].Add(new { idx = i, val = FC_fuel > 0 && !FC_eta_missing ? (FC_power / FC_fuel * 100).ToString("0.0") : "-" });
                        data.Add(new { cname = "fc_power", data = __Edata[200] });
                        data.Add(new { cname = "fc_eta", data = __Edata[202] });
                    }
                    {
                        //리모델링 전
                        double FC_power = 0, FC_fuel = 0;
                        bool FC_eta_missing = false;
                        ArrayList FC_Num = new ArrayList();
                        // 기존 계산 순서대로 난방을 먼저 읽고 공유 급탕 설비는 중복 집계하지 않는다.
                        Value = Program.DB.querySQL(res[0][0], "Select 연료전지번호,연료전지대수 From HeatingSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지' Union All Select 연료전지번호,연료전지대수 From DHWSystem_Form Where 주요설비='연료전지' Or 보조설비1='연료전지' Or 보조설비2='연료전지'");
                        for (int a = 0; a < Value.Length; a++)
                        {
                            string[] FC_numbers = Value[a][0].Split('+');
                            string[] FC_counts = Value[a][1].Split('+');
                            for (int fcIndex = 0; fcIndex < FC_numbers.Length && fcIndex < FC_counts.Length; fcIndex++)
                            {
                                if (string.IsNullOrEmpty(FC_numbers[fcIndex]) || FC_Num.Contains(FC_numbers[fcIndex])) { continue; }
                                FC_Num.Add(FC_numbers[fcIndex]);
                                string[][] FCValue = Program.DB.getValue(res[0][0], "User_FC", "전기출력,전기효율", "번호='" + FC_numbers[fcIndex].Replace("'", "''") + "'");
                                if (FCValue.Length == 0) { continue; }
                                double power = Program.UTIL.ToDoubleOrZero(FCValue[0][0]) * Program.UTIL.ToDoubleOrZero(FC_counts[fcIndex]);
                                if (power <= 0) { continue; }
                                FC_power += power;
                                double eta = Program.UTIL.ToDoubleOrZero(FCValue[0][1]);
                                if (eta <= 0) { FC_eta_missing = true; continue; }
                                FC_fuel += power / (eta / 100);
                            }
                        }
                        __Edata2[200].Add(new { idx = i, val = FC_power > 0 ? FC_power.ToString("#,##0.0") : "-" });
                        __Edata2[202].Add(new { idx = i, val = FC_fuel > 0 && !FC_eta_missing ? (FC_power / FC_fuel * 100).ToString("0.0") : "-" });
                        data.Add(new { cname = "fc_power2", data = __Edata2[200] });
                        data.Add(new { cname = "fc_eta2", data = __Edata2[202] });
                    }
                    #endregion

                    #region 리모델링 후 소요량
                    double[] 난방 = new double[12], 냉방 = new double[12], 급탕 = new double[12], 조명 = new double[12], 공조 = new double[12], 기저 = new double[12], 신재생 = new double[12], 총전기 = new double[12], 총가스 = new double[12], 총소요량 = new double[12];
                    double 연간소요량 = 0, 연간전기 = 0, 연간가스 = 0;

                    double 난방소 = 0, 냉방소 = 0, 급탕소 = 0, 조명소 = 0, 공조소 = 0, 소요량합계 = 0; //단위면적당값
                    double tCO2 = 0, TOE = 0, 연간1차 = 0;
                    double 난방1차 = 0, 냉방1차 = 0, 급탕1차 = 0, 조명1차 = 0, 공조1차 = 0;
                    double 일차소요량 = 0, 전기생산 = 0, 열생산 = 0, 자립률 = 0;
                    double[] 난방1 = new double[12], 냉방1 = new double[12], 급탕1 = new double[12], 조명1 = new double[12], 공조1 = new double[12];

                    {
                       
                        for (int mth = 0; mth < 12; mth++)
                        {
                            string[][] RES1 = Program.DB.getValue(DB.type.ProjDB, "RESystem_Result", "SUM(총에너지)", "생산유형='전기'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] RES2 = Program.DB.getValue(DB.type.ProjDB, "RESystem_Result", "SUM(총에너지)", "생산유형='열'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Final1 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Final2 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "not 연료='전기' and not 연료='전체'  and 월 ='" + (mth + 1).ToString() + "월'");
                            if (Final1.Length > 0)
                            {
                                난방[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][0]);
                                냉방[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][1]);
                                급탕[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][2]);
                                조명[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][3]);
                                공조[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][4]);
                                if (Final1[0][5] != null && Final1[0][5] != "")
                                {
                                    기저[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][5]);
                                }
                                if (RES1.Length > 0 && RES1[0][0] != "")
                                { 신재생[mth] = Program.UTIL.ToDoubleOrZero(RES1[0][0]); }
                                총전기[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][7]) - 기저[mth];
                            }
                            if (Final2.Length > 0)
                            {
                                난방[mth] = 난방[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][0]);
                                냉방[mth] = 냉방[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][1]);
                                급탕[mth] = 급탕[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][2]);
                                조명[mth] = 조명[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][3]);
                                공조[mth] = 공조[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][4]);
                                if (Final2[0][5] != null && Final2[0][5] != "")
                                {
                                    기저[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][5]);
                                }
                                if (RES2.Length > 0 && RES2[0][0] != "")
                                {
                                    신재생[mth] = 신재생[mth] + Program.UTIL.ToDoubleOrZero(RES2[0][0]);
                                }
                                총가스[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][7]) - 기저[mth];
                            }

                            난방[mth] = double.IsNaN(난방[mth]) ? 0 : 난방[mth];
                            냉방[mth] = double.IsNaN(냉방[mth]) ? 0 : 냉방[mth];
                            급탕[mth] = double.IsNaN(급탕[mth]) ? 0 : 급탕[mth];
                            조명[mth] = double.IsNaN(조명[mth]) ? 0 : 조명[mth];
                            공조[mth] = double.IsNaN(공조[mth]) ? 0 : 공조[mth];
                            신재생[mth] = double.IsNaN(신재생[mth]) ? 0 : 신재생[mth];
                            기저[mth] = double.IsNaN(기저[mth]) ? 0 : 기저[mth];
                            총가스[mth] = double.IsNaN(총가스[mth]) ? 0 : 총가스[mth];
                            총전기[mth] = double.IsNaN(총전기[mth]) ? 0 : 총전기[mth];

                            총소요량[mth] = 총전기[mth] + 총가스[mth];

                        }

                        for (int mth = 0; mth < 12; mth++)
                        {
                            연간전기 += 총전기[mth];
                            연간가스 += 총가스[mth];
                            연간소요량 += 총소요량[mth];
                            __data[36].Add(new { idx = i * 12 + mth, val = 난방[mth].ToString("#,##0") });
                            __data[37].Add(new { idx = i * 12 + mth, val = 냉방[mth].ToString("#,##0") });
                            __data[38].Add(new { idx = i * 12 + mth, val = 급탕[mth].ToString("#,##0") });
                            __data[39].Add(new { idx = i * 12 + mth, val = 조명[mth].ToString("#,##0") });
                            __data[40].Add(new { idx = i * 12 + mth, val = 공조[mth].ToString("#,##0") });
                            __data[41].Add(new { idx = i * 12 + mth, val = 신재생[mth].ToString("#,##0") });
                            __data[42].Add(new { idx = i * 12 + mth, val = 총소요량[mth].ToString("#,##0") });
                            난방소 += 난방[mth];
                            냉방소 += 냉방[mth];
                            급탕소 += 급탕[mth];
                            조명소 += 조명[mth];
                            공조소 += 공조[mth];
                        }
                        tCO2 = 연간전기 * 0.4747 / 1000000 * 1000 + 연간가스 / 38.9 / 0.277778 * 38.5 * 15.236 / 1000000 * 44 / 12 * 1000 / 1000;
                        TOE = 연간전기 * 0.00023 + 연간가스 / 38.9 / 0.277778 * 0.00103;
                        연간1차 = 연간전기 * 2.75 + 연간가스 * 1.1;

                        난방소 = 면적당(난방소, 부문면적[0]);
                        냉방소 = 면적당(냉방소, 부문면적[1]);
                        급탕소 = 면적당(급탕소, 부문면적[2]);
                        조명소 = 면적당(조명소, 부문면적[3]);
                        공조소 = 면적당(공조소, 부문면적[4]);
                        소요량합계 = 난방소 + 냉방소 + 급탕소 + 조명소 + 공조소;

                        //1차에너지소요량 계산식: 지역난방,전기,가스,기름 [임시작성]
                        for (int mth = 0; mth < 12; mth++)
                        {
                            string[][] Fi1 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Fi2 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "(연료='가스' OR 연료='기름')  and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Fi3 = Program.DB.getValue(DB.type.ProjDB, "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='지역난방' and 월 ='" + (mth + 1).ToString() + "월'");
                            if (Fi1.Length > 0)
                            {
                                난방1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75;
                                냉방1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75;
                                급탕1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75;
                                조명1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75;
                                공조1[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75;
                            }
                            if (Fi2.Length > 0)
                            {
                                난방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][0]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][0]) * 1.1;
                                냉방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][1]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][1]) * 1.1;
                                급탕1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][2]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][2]) * 1.1;
                                조명1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][3]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][3]) * 1.1;
                                공조1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][4]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][4]) * 1.1;
                            }
                            if (Fi3.Length > 0)
                            {
                                난방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][0]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][0]) * 0.728;
                                냉방1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][1]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][1]) * 0.728;
                                급탕1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][2]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][2]) * 0.728;
                                조명1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][3]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][3]) * 0.728;
                                공조1[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][4]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][4]) * 0.728;
                            }
                        }

                        for (int g = 0; g < 12; g++)
                        {
                            난방1차 += 난방1[g];
                            냉방1차 += 냉방1[g];
                            급탕1차 += 급탕1[g];
                            조명1차 += 조명1[g];
                            공조1차 += 공조1[g];
                        }

                        // 1차에너지소요량 = Σ(부문 1차 소요량 ÷ 부문 공간 바닥면적), 자립률 = 순생산 ÷ 일차총소요량(신재생 차감 전)
                        double[] 신재생1차 = Calc_신재생1차(번호[i][0]);
                        일차소요량 = 면적당(난방1차, 부문면적[0]) + 면적당(냉방1차, 부문면적[1]) + 면적당(급탕1차, 부문면적[2]) + 면적당(조명1차, 부문면적[3]) + 면적당(공조1차, 부문면적[4]);
                        전기생산 = 면적당(신재생1차[0], 부문면적[5]);
                        열생산 = 면적당(신재생1차[1], 부문면적[5]);
                        double 순생산 = 면적당(신재생1차[0] + 신재생1차[1] - 신재생1차[2], 부문면적[5]);
                        double 일차총소요량 = Calc_일차총소요량(번호[i][0], 부문면적);
                        자립률 = 일차총소요량 > 0 ? 순생산 / 일차총소요량 : 0;

                        __data[155].Add(new { idx = i, val = 면적당(난방1차, 부문면적[0]).ToString("0.0") });
                        __data[156].Add(new { idx = i, val = 면적당(냉방1차, 부문면적[1]).ToString("0.0") });
                        __data[157].Add(new { idx = i, val = 면적당(급탕1차, 부문면적[2]).ToString("0.0") });
                        __data[158].Add(new { idx = i, val = 면적당(조명1차, 부문면적[3]).ToString("0.0") });
                        __data[159].Add(new { idx = i, val = 면적당(공조1차, 부문면적[4]).ToString("0.0") });
                        __data[160].Add(new { idx = i, val = 일차소요량.ToString("#,##0") });
                        __data[161].Add(new { idx = i, val = 전기생산.ToString("#,##0") });
                        __data[162].Add(new { idx = i, val = 열생산.ToString("#,##0") });
                        __data[163].Add(new { idx = i, val = 자립률.ToString("P1") });
                        __data[165].Add(new { idx = i, val = 일차총소요량.ToString("#,##0") });


                        탄소배출량 = 면적당(tCO2, 부문면적[5]) * 1000;
                        __data[147].Add(new { idx = i, val = 탄소배출량.ToString("0.00") });
                        __data[148].Add(new { idx = i, val = 순바닥면적.ToString("0.00") });

                        __data[149].Add(new { idx = i, val = 난방소.ToString("0.00") });
                        __data[150].Add(new { idx = i, val = 냉방소.ToString("0.00") });
                        __data[151].Add(new { idx = i, val = 급탕소.ToString("0.00") });
                        __data[152].Add(new { idx = i, val = 조명소.ToString("0.00") });
                        __data[153].Add(new { idx = i, val = 공조소.ToString("0.00") });
                        __data[154].Add(new { idx = i, val = 소요량합계.ToString("#,##0") });

                        __data[43].Add(new { idx = i, val = (연간소요량).ToString("#,##0") });
                        __data[44].Add(new { idx = i, val = 소요량합계.ToString("0.0") });
                        __data[45].Add(new { idx = i, val = tCO2.ToString("0.0") });
                        __data[46].Add(new { idx = i, val = TOE.ToString("0.0") });
                        __data[53].Add(new { idx = i, val = (연간1차).ToString("#,##0") });
                        __data[54].Add(new { idx = i, val = 일차소요량.ToString("0.0") });
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "qh_mth", data = __data[36] }); //난방에너지소요량
                        data.Add(new { cname = "qc_mth", data = __data[37] }); //냉방에너지소요량
                        data.Add(new { cname = "qw_mth", data = __data[38] }); //급탕에너지소요량
                        data.Add(new { cname = "ql_mth", data = __data[39] }); //조명에너지소요량
                        data.Add(new { cname = "qv_mth", data = __data[40] }); //공조에너지소요량
                        data.Add(new { cname = "qreg_mth", data = __data[41] }); //신재생에너지생산량
                        data.Add(new { cname = "qf_mth", data = __data[42] });  //총에너지소요량
                        data.Add(new { cname = "qfa", data = __data[43] });
                        data.Add(new { cname = "qfa_area", data = __data[44] });
                        data.Add(new { cname = "tco2", data = __data[45] });
                        data.Add(new { cname = "toe", data = __data[46] });
                        data.Add(new { cname = "qpa", data = __data[53] });
                        data.Add(new { cname = "qpa_area", data = __data[54] });

                        data.Add(new { cname = "tco2area", data = __data[147] }); //단위면적당 CO2 배출량
                        data.Add(new { cname = "energyArea", data = __data[148] }); //단위면적당 CO2 배출량

                        data.Add(new { cname = "heatingend", data = __data[149] }); //단위면적당 난방에너지소요량
                        data.Add(new { cname = "coolingend", data = __data[150] }); //단위면적당 냉방에너지소요량
                        data.Add(new { cname = "hotwaterend", data = __data[151] }); //단위면적당 급탕에너지소요량
                        data.Add(new { cname = "lightend", data = __data[152] }); //단위면적당 조명에너지소요량
                        data.Add(new { cname = "ventend", data = __data[153] }); //단위면적당 공조에너지소요량
                        data.Add(new { cname = "sumend", data = __data[154] }); //단위면적당 총에너지소요량

                        data.Add(new { cname = "heatingpri", data = __data[155] }); //1차난방에너지소요량
                        data.Add(new { cname = "coolingpri", data = __data[156] }); //1차냉방에너지소요량
                        data.Add(new { cname = "hotwaterpri", data = __data[157] }); //1차급탕에너지소요량
                        data.Add(new { cname = "lightpri", data = __data[158] }); //1차조명에너지소요량
                        data.Add(new { cname = "ventpri", data = __data[159] }); //1차공조에너지소요량
                        data.Add(new { cname = "sumpri", data = __data[160] }); //1차총에너지소요량
                        data.Add(new { cname = "elecprod", data = __data[161] }); //1차전기에너지생산량
                        data.Add(new { cname = "heatprod", data = __data[162] }); //1차열에너지생산량
                        data.Add(new { cname = "rer", data = __data[163] }); //자립률
                        data.Add(new { cname = "totpri", data = __data[165] }); //1차에너지 총소요량

                        //에너지등급

                        string 등급 = ZEB등급(번호[i][0], 일차소요량, 자립률);

                        __data[180].Add(new { idx = i, val = 등급 });
                        data.Add(new { cname = "zebLevel", data = __data[180] }); //등급

                        List<object> 난방소요량chart = new List<object>();
                        List<object> 냉방소요량chart = new List<object>();
                        List<object> 급탕소요량chart = new List<object>();
                        List<object> 조명소요량chart = new List<object>();
                        List<object> 공조소요량chart = new List<object>();
                        List<object> 기저소요량chart = new List<object>();
                        for (int mth = 0; mth < 12; mth++)
                        {
                            난방소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(난방[mth].ToString())), 0) + 0);
                            냉방소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(냉방[mth].ToString())), 0) + 0);
                            급탕소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(급탕[mth].ToString())), 0) + 0);
                            조명소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(조명[mth].ToString())), 0) + 0);
                            공조소요량chart.Add(Math.Round(double.Parse(Program.UTIL.asFixed(공조[mth].ToString())), 0) + 0);
                        }
                        chart_난방소요량.Add(System.Text.Json.JsonSerializer.Serialize(난방소요량chart.ToArray()));
                        chart_냉방소요량.Add(System.Text.Json.JsonSerializer.Serialize(냉방소요량chart.ToArray()));
                        chart_급탕소요량.Add(System.Text.Json.JsonSerializer.Serialize(급탕소요량chart.ToArray()));
                        chart_조명소요량.Add(System.Text.Json.JsonSerializer.Serialize(조명소요량chart.ToArray()));
                        chart_공조소요량.Add(System.Text.Json.JsonSerializer.Serialize(공조소요량chart.ToArray()));
                        chart_공조소요량.Add(System.Text.Json.JsonSerializer.Serialize(공조소요량chart.ToArray()));
                        double max = 0;
                        for (int mth = 0; mth < 12; mth++)
                        {
                            if (max < 총소요량[mth])
                            {
                                max = 총소요량[mth];
                            }
                        }
                        if (charts != "") charts += ",";
                        charts += "{data:[" +
                        "{type:\"bar\",barPercentage:0.4,label:\"급탕 에너지소요량 [kWh]\",data:" + chart_급탕소요량[i] + ",borderColor:\"#A9D18E\",backgroundColor:\"#A9D18E\",dash:false}," +
                        "{type:\"bar\",barPercentage:0.4,label:\"공조 에너지소요량 [kWh]\",data:" + chart_공조소요량[i] + ",borderColor:\"#70AD47\",backgroundColor:\"#70AD47\",dash:false}," +
                        "{type:\"bar\",barPercentage:0.4,label:\"조명 에너지소요량 [kWh]\",data:" + chart_조명소요량[i] + ",borderColor:\"#FFD966\",backgroundColor:\"#FFD966\",dash:false}," +
                        "{type:\"bar\",barPercentage:0.4,label:\"난방 에너지소요량 [kWh]\",data:" + chart_난방소요량[i] + ",borderColor:\"#F4B183\",backgroundColor:\"#F4B183\",dash:false}," +
                        "{type:\"bar\",barPercentage:0.4,label:\"냉방 에너지소요량 [kWh]\",data:" + chart_냉방소요량[i] + ",borderColor:\"#9DC3E6\",backgroundColor:\"#9DC3E6\",dash:false}," +
                        "],max:" + (Math.Round(max / 1000) * 1000 + 500).ToString("0") + ",step:100,legend:true,stacked:true}";
                    }
                    #endregion

                    #region 리모델링 전 소요량
                    double[] 난방2 = new double[12], 냉방2 = new double[12], 급탕2 = new double[12], 조명2 = new double[12], 공조2 = new double[12], 기저2 = new double[12], 신재생2 = new double[12], 총전기2 = new double[12], 총가스2 = new double[12], 총소요량2 = new double[12];
                    double 연간소요량2 = 0, 연간전기2 = 0, 연간가스2 = 0;

                    double 난방소2 = 0, 냉방소2 = 0, 급탕소2 = 0, 조명소2 = 0, 공조소2 = 0, 소요량합계2 = 0; //단위면적당값
                    double tCO22 = 0, TOE2 = 0, 연간1차2 = 0;
                    double 난방1차2 = 0, 냉방1차2 = 0, 급탕1차2 = 0, 조명1차2 = 0, 공조1차2 = 0;
                    double 일차소요량2 = 0, 전기생산2 = 0, 열생산2 = 0, 자립률2 = 0;
                    double[] 난방12 = new double[12], 냉방12 = new double[12], 급탕12 = new double[12], 조명12 = new double[12], 공조12 = new double[12];
                    {
                    
                        for (int mth = 0; mth < 12; mth++)
                        {
                            string[][] RES1 = Program.DB.getValue(res[0][0], "RESystem_Result", "SUM(총에너지)", "생산유형='전기'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] RES2 = Program.DB.getValue(res[0][0], "RESystem_Result", "SUM(총에너지)", "생산유형='열'and 생산소비='생산' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Final1 = Program.DB.getValue(res[0][0], "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Final2 = Program.DB.getValue(res[0][0], "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "not 연료='전기' and not 연료='전체'  and 월 ='" + (mth + 1).ToString() + "월'");
                            if (Final1.Length > 0)
                            {
                                난방2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][0]);
                                냉방2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][1]);
                                급탕2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][2]);
                                조명2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][3]);
                                공조2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][4]);
                                if (Final1[0][5] != null && Final1[0][5] != "")
                                {
                                    기저2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][5]);
                                }
                                if (RES1.Length > 0 && RES1[0][0] != "")
                                { 신재생2[mth] = Program.UTIL.ToDoubleOrZero(RES1[0][0]); }
                                총전기2[mth] = Program.UTIL.ToDoubleOrZero(Final1[0][7]) - 기저2[mth];
                            }
                            if (Final2.Length > 0)
                            {
                                난방2[mth] = 난방2[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][0]);
                                냉방2[mth] = 냉방2[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][1]);
                                급탕2[mth] = 급탕2[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][2]);
                                조명2[mth] = 조명2[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][3]);
                                공조2[mth] = 공조2[mth] + Program.UTIL.ToDoubleOrZero(Final2[0][4]);
                                if (Final2[0][5] != null && Final2[0][5] != "")
                                {
                                    기저2[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][5]);
                                }
                                if (RES2.Length > 0 && RES2[0][0] != "")
                                {
                                    신재생2[mth] = 신재생2[mth] + Program.UTIL.ToDoubleOrZero(RES2[0][0]);
                                }
                                총가스2[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][7]) - 기저2[mth];
                            }

                            난방2[mth] = double.IsNaN(난방2[mth]) ? 0 : 난방2[mth];
                            냉방2[mth] = double.IsNaN(냉방2[mth]) ? 0 : 냉방2[mth];
                            급탕2[mth] = double.IsNaN(급탕2[mth]) ? 0 : 급탕2[mth];
                            조명2[mth] = double.IsNaN(조명2[mth]) ? 0 : 조명2[mth];
                            공조2[mth] = double.IsNaN(공조2[mth]) ? 0 : 공조2[mth];
                            신재생2[mth] = double.IsNaN(신재생2[mth]) ? 0 : 신재생2[mth];
                            기저2[mth] = double.IsNaN(기저2[mth]) ? 0 : 기저2[mth];
                            총가스2[mth] = double.IsNaN(총가스2[mth]) ? 0 : 총가스2[mth];
                            총전기2[mth] = double.IsNaN(총전기2[mth]) ? 0 : 총전기2[mth];

                            총소요량2[mth] = 총전기2[mth] + 총가스2[mth];

                        }


                        for (int mth = 0; mth < 12; mth++)
                        {
                            연간전기2 += 총전기2[mth];
                            연간가스2 += 총가스2[mth];
                            연간소요량2 += 총소요량2[mth];
                            난방소2 += 난방2[mth];
                            냉방소2 += 냉방2[mth];
                            급탕소2 += 급탕2[mth];
                            조명소2 += 조명2[mth];
                            공조소2 += 공조2[mth];
                        }
                        tCO22 = 연간전기2 * 0.4747 / 1000000 * 1000 + 연간가스2 / 38.9 / 0.277778 * 38.5 * 15.236 / 1000000 * 44 / 12 * 1000 / 1000;
                        TOE2 = 연간전기2 * 0.00023 + 연간가스2 / 38.9 / 0.277778 * 0.00103;
                        연간1차2 = 연간전기2 * 2.75 + 연간가스2 * 1.1;

                        난방소2 = 면적당(난방소2, 부문면적2[0]);
                        냉방소2 = 면적당(냉방소2, 부문면적2[1]);
                        급탕소2 = 면적당(급탕소2, 부문면적2[2]);
                        조명소2 = 면적당(조명소2, 부문면적2[3]);
                        공조소2 = 면적당(공조소2, 부문면적2[4]);
                        소요량합계2 = 난방소2 + 냉방소2 + 급탕소2 + 조명소2 + 공조소2;

                        //1차에너지소요량 계산식: 지역난방,전기,가스,기름 [임시작성]
                        for (int mth = 0; mth < 12; mth++)
                        {
                            string[][] Fi1 = Program.DB.getValue(res[0][0], "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='전기' and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Fi2 = Program.DB.getValue(res[0][0], "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "(연료='가스' OR 연료='기름')  and 월 ='" + (mth + 1).ToString() + "월'");
                            string[][] Fi3 = Program.DB.getValue(res[0][0], "FinalEnergy_Result", "난방,냉방,급탕,조명,공조,신재생에너지,총에너지소요량,기저에너지", "연료='지역난방' and 월 ='" + (mth + 1).ToString() + "월'");
                            if (Fi1.Length > 0)
                            {
                                난방12[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][0]) * 2.75;
                                냉방12[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][1]) * 2.75;
                                급탕12[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][2]) * 2.75;
                                조명12[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][3]) * 2.75;
                                공조12[mth] = double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75) ? 0 : Program.UTIL.ToDoubleOrZero(Fi1[0][4]) * 2.75;
                            }
                            if (Fi2.Length > 0)
                            {
                                난방12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][0]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][0]) * 1.1;
                                냉방12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][1]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][1]) * 1.1;
                                급탕12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][2]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][2]) * 1.1;
                                조명12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][3]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][3]) * 1.1;
                                공조12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi2[0][4]) * 1.1) ? 0 : Program.UTIL.ToDoubleOrZero(Fi2[0][4]) * 1.1;
                            }
                            if (Fi3.Length > 0)
                            {
                                난방12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][0]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][0]) * 0.728;
                                냉방12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][1]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][1]) * 0.728;
                                급탕12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][2]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][2]) * 0.728;
                                조명12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][3]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][3]) * 0.728;
                                공조12[mth] += double.IsNaN(Program.UTIL.ToDoubleOrZero(Fi3[0][4]) * 0.728) ? 0 : Program.UTIL.ToDoubleOrZero(Fi3[0][4]) * 0.728;
                            }
                        }

                        for (int g = 0; g < 12; g++)
                        {
                            난방1차2 += 난방12[g];
                            냉방1차2 += 냉방12[g];
                            급탕1차2 += 급탕12[g];
                            조명1차2 += 조명12[g];
                            공조1차2 += 공조12[g];
                        }

                        // 1차에너지소요량 = Σ(부문 1차 소요량 ÷ 부문 공간 바닥면적), 자립률 = 순생산 ÷ 일차총소요량(신재생 차감 전)
                        double[] 신재생1차2 = Calc_신재생1차(res[0][0]);
                        일차소요량2 = 면적당(난방1차2, 부문면적2[0]) + 면적당(냉방1차2, 부문면적2[1]) + 면적당(급탕1차2, 부문면적2[2]) + 면적당(조명1차2, 부문면적2[3]) + 면적당(공조1차2, 부문면적2[4]);
                        전기생산2 = 면적당(신재생1차2[0], 부문면적2[5]);
                        열생산2 = 면적당(신재생1차2[1], 부문면적2[5]);
                        double 순생산2 = 면적당(신재생1차2[0] + 신재생1차2[1] - 신재생1차2[2], 부문면적2[5]);
                        double 일차총소요량2 = Calc_일차총소요량(res[0][0], 부문면적2);
                        자립률2 = 일차총소요량2 > 0 ? 순생산2 / 일차총소요량2 : 0;

                        __data2[155].Add(new { idx = i, val = 면적당(난방1차2, 부문면적2[0]).ToString("0.0") });
                        __data2[156].Add(new { idx = i, val = 면적당(냉방1차2, 부문면적2[1]).ToString("0.0") });
                        __data2[157].Add(new { idx = i, val = 면적당(급탕1차2, 부문면적2[2]).ToString("0.0") });
                        __data2[158].Add(new { idx = i, val = 면적당(조명1차2, 부문면적2[3]).ToString("0.0") });
                        __data2[159].Add(new { idx = i, val = 면적당(공조1차2, 부문면적2[4]).ToString("0.0") });
                        __data2[160].Add(new { idx = i, val = 일차소요량2.ToString("#,##0") });
                        __data2[161].Add(new { idx = i, val = 전기생산2.ToString("#,##0") });
                        __data2[162].Add(new { idx = i, val = 열생산2.ToString("#,##0") });
                        __data2[163].Add(new { idx = i, val = 자립률2.ToString("P1") });
                        __data2[165].Add(new { idx = i, val = 일차총소요량2.ToString("#,##0") });


                        탄소배출량2 = 면적당(tCO22, 부문면적2[5]) * 1000;
                        __data2[147].Add(new { idx = i, val = 탄소배출량2.ToString("0.00") });
                        __data2[148].Add(new { idx = i, val = 순바닥면적2.ToString("0.00") });

                        __data2[149].Add(new { idx = i, val = 난방소2.ToString("0.00") });
                        __data2[150].Add(new { idx = i, val = 냉방소2.ToString("0.00") });
                        __data2[151].Add(new { idx = i, val = 급탕소2.ToString("0.00") });
                        __data2[152].Add(new { idx = i, val = 조명소2.ToString("0.00") });
                        __data2[153].Add(new { idx = i, val = 공조소2.ToString("0.00") });
                        __data2[154].Add(new { idx = i, val = 소요량합계2.ToString("#,##0") });

                        __data2[43].Add(new { idx = i, val = (연간소요량2).ToString("#,##0") });
                        __data2[44].Add(new { idx = i, val = 소요량합계2.ToString("0.0") });
                        __data2[45].Add(new { idx = i, val = tCO22.ToString("0.0") });
                        __data2[46].Add(new { idx = i, val = TOE2.ToString("0.0") });
                        __data2[53].Add(new { idx = i, val = (연간1차2).ToString("#,##0") });
                        __data2[54].Add(new { idx = i, val = 일차소요량2.ToString("0.0") });
                        ////////////////////////////////////////////////////////////////////
                        data.Add(new { cname = "qfa2", data = __data2[43] });
                        data.Add(new { cname = "qfa_area2", data = __data2[44] });
                        data.Add(new { cname = "tco22", data = __data2[45] });
                        data.Add(new { cname = "toe2", data = __data2[46] });
                        data.Add(new { cname = "qpa2", data = __data2[53] });
                        data.Add(new { cname = "qpa_area2", data = __data2[54] });

                        data.Add(new { cname = "tco2area2", data = __data2[147] }); //단위면적당 CO2 배출량
                        data.Add(new { cname = "energyArea2", data = __data2[148] }); //단위면적당 CO2 배출량

                        data.Add(new { cname = "heatingend2", data = __data2[149] }); //단위면적당 난방에너지소요량
                        data.Add(new { cname = "coolingend2", data = __data2[150] }); //단위면적당 냉방에너지소요량
                        data.Add(new { cname = "hotwaterend2", data = __data2[151] }); //단위면적당 급탕에너지소요량
                        data.Add(new { cname = "lightend2", data = __data2[152] }); //단위면적당 조명에너지소요량
                        data.Add(new { cname = "ventend2", data = __data2[153] }); //단위면적당 공조에너지소요량
                        data.Add(new { cname = "sumend2", data = __data2[154] }); //단위면적당 총에너지소요량

                        data.Add(new { cname = "heatingpri2", data = __data2[155] }); //1차난방에너지소요량
                        data.Add(new { cname = "coolingpri2", data = __data2[156] }); //1차냉방에너지소요량
                        data.Add(new { cname = "hotwaterpri2", data = __data2[157] }); //1차급탕에너지소요량
                        data.Add(new { cname = "lightpri2", data = __data2[158] }); //1차조명에너지소요량
                        data.Add(new { cname = "ventpri2", data = __data2[159] }); //1차공조에너지소요량
                        data.Add(new { cname = "sumpri2", data = __data2[160] }); //1차총에너지소요량
                        data.Add(new { cname = "elecprod2", data = __data2[161] }); //1차전기에너지생산량
                        data.Add(new { cname = "heatprod2", data = __data2[162] }); //1차열에너지생산량
                        data.Add(new { cname = "rer2", data = __data2[163] }); //자립률
                        data.Add(new { cname = "totpri2", data = __data2[165] }); //1차에너지 총소요량

                    }
                    #endregion

                    #region 절감량 

                    ////////////////////////////////////////////////////////////////////
;
                    __saving[0].Add(new { idx = i, val = (tCO22 - tCO2).ToString("0.0") });
                    __saving[1].Add(new { idx = i, val = (TOE2 - TOE).ToString("0.0") });
                    __saving[2].Add(new { idx = i, val = (탄소배출량2 - 탄소배출량).ToString("0.00") });


                    __saving[3].Add(new { idx = i, val = (면적당(난방1차2, 부문면적2[0]) - 면적당(난방1차, 부문면적[0])).ToString("0.0") });
                    __saving[4].Add(new { idx = i, val = (면적당(냉방1차2, 부문면적2[1]) - 면적당(냉방1차, 부문면적[1])).ToString("0.0") });
                    __saving[5].Add(new { idx = i, val = (면적당(급탕1차2, 부문면적2[2]) - 면적당(급탕1차, 부문면적[2])).ToString("0.0") });
                    __saving[6].Add(new { idx = i, val = (면적당(조명1차2, 부문면적2[3]) - 면적당(조명1차, 부문면적[3])).ToString("0.0") });
                    __saving[7].Add(new { idx = i, val = (면적당(공조1차2, 부문면적2[4]) - 면적당(공조1차, 부문면적[4])).ToString("0.0") });
                    __saving[8].Add(new { idx = i, val = (일차소요량2 - 일차소요량).ToString("0.0") });

                    __saving[9].Add(new { idx = i, val = (전기생산 - 전기생산2).ToString("#,##0") });
                    __saving[10].Add(new { idx = i, val = (열생산 - 열생산2).ToString("#,##0") });
                    __saving[11].Add(new { idx = i, val = (자립률 - 자립률2).ToString("P1") });


                    data.Add(new { cname = "tco2_saving", data = __saving[0] });
                    data.Add(new { cname = "toe_saving", data = __saving[1] });
                    data.Add(new { cname = "tco2area_saving", data = __saving[2] }); //단위면적당 CO2 배출량
                    data.Add(new { cname = "heatingpri_saving", data = __saving[3] }); //1차난방에너지소요량
                    data.Add(new { cname = "coolingpri_saving", data = __saving[4] }); //1차냉방에너지소요량
                    data.Add(new { cname = "hotwaterpri_saving", data = __saving[5] }); //1차급탕에너지소요량
                    data.Add(new { cname = "lightpri_saving", data = __saving[6] }); //1차조명에너지소요량
                    data.Add(new { cname = "ventpri_saving", data = __saving[7] }); //1차공조에너지소요량
                    data.Add(new { cname = "sumpri_saving", data = __saving[8] }); //1차총에너지소요량
                    data.Add(new { cname = "elecprod_plus", data = __saving[9] }); //1차전기에너지생산량
                    data.Add(new { cname = "heatprod_plus", data = __saving[10] }); //1차열에너지생산량
                    data.Add(new { cname = "rer_plus", data = __saving[11] }); //자립률

                    #endregion 
                    items.Add("MainReport_After.html");
                    charts += "," + Report_EnergyDetail(items, data);
                    s = System.Text.Json.JsonSerializer.Serialize(items.ToArray());
                    s2 = System.Text.Json.JsonSerializer.Serialize(data.ToArray());
                    System.Text.Json.JsonSerializer.Serialize(__data[10].ToArray());
                    
                    Debug.Print("start");
                   
                    return "init(" + s + "," + s2 + "," + "[" + charts + "])";
                }
            }
            return null;
        }
        private void button1_Click(object sender, EventArgs e)
        {
            webView21.CoreWebView2.ShowPrintUI();
        }
    }
}