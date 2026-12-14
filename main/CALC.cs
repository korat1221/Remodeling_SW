using System;
using System.Collections;
using System.Security.Policy;

namespace main
{
    internal class CALC
    {
        public static ArrayList zone = new ArrayList();
        public static ArrayList zonelight = new ArrayList();
        public static ArrayList zoneDHU = new ArrayList();
        public static Cal_Climate Climate = new Cal_Climate(); // 프로젝트당 하나만 생성 — 지역/위도/경도가 바뀌면 Run_Climate()가 이 인스턴스 배열을 덮어씀

        // (기울기,방위각)을 1도 반올림한 키로 묶은 표면별 월평균 일사량[W/m2] 캐시(시간 평균, QSopCalc/QStrCalc가 ×24×dmth로 직접 월 누적을 만듦) — Run_Climate_Envelope()가 채움
        public static Dictionary<(int Degree, int Direction), double[]> Itot_mth = new Dictionary<(int, int), double[]>();
        // Itot_mth와 같은 키·같은 시점에 채우는 총직달(식37)·총산란(식38) 월평균[W/m2] — ZoneShade 음영계수의 직달·산란 가중치
        public static Dictionary<(int Degree, int Direction), double[]> Idir_mth = new Dictionary<(int, int), double[]>();
        public static Dictionary<(int Degree, int Direction), double[]> Idif_mth = new Dictionary<(int, int), double[]>();
        private static string lastSite = ""; // 지역이 바뀌면 Climate뿐 아니라 Itot_mth도 여기서 같이 무효화함

        public CALC()
        {
            _calculations["모두계산"] = new Func<bool>(Run_All);
            _calculations["존계산"] = new Func<bool>(Run_Zone);
            _calculations["공조계산"] = new Func<bool>(Run_AHU);
            _calculations["요소기술계산"] = new Func<bool>(AltCalc);

        }
        public static bool Run_Climate()
        {
            if (!Run_Climate_Site()) return false;
            Run_Climate_Envelope();

            return true;
        }

        public static bool Run_Climate_Site()
        {
            string[][] rows = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "지역,위도,경도", "");
            if (rows.Length == 0) return false;

            string region = rows[0][0];
            double lat = Program.UTIL.ToDoubleOrZero(rows[0][1]);
            double lon = Program.UTIL.ToDoubleOrZero(rows[0][2]);
            if (region == "" || lat == 0 || lon == 0) return false;
            string site = region + "_" + lat + "_" + lon;
            if (site != lastSite)
            {
                Climate.LoadData_Weather();
                Climate.Cal_SolarTime();
                Climate.Cal_SolarPosition();
                Climate.Cal_SkyClearness();
                Climate.Cal_BrightnessCoeff();
                Itot_mth.Clear(); // 예전 지역 기준으로 캐시된 표면별 일사량은 여기서 같이 버림
                Idir_mth.Clear();
                Idif_mth.Clear();
            }

            lastSite = site;
            return true;
        }

        // 3D 익스포터(Zoning.js _asAzimuth)가 내는 값(북=90,동=180,남=270,서=0/360, 로컬 좌표축 기준)을
        // Cal_Itot()이 기대하는 γic(ISO 52010-1, 남=0,동=+90,북=180,서=-90)로 변환. 3D 쪽은 안 건드리고
        // DB엔 원본 그대로 저장 — 이 변환은 여기(Itot_mth 키 생성)와 Cal_HCneed.cs의 Direction_angle()
        // 양쪽에서 동일하게 적용해야 캐시 키가 서로 맞음.
        public static int ConvertDirectionAngle(double rawDirection)
        {
            double Direction = 270 - rawDirection;
            if (Direction > 180) Direction = Direction - 360;
            if (Direction < -180) Direction = Direction + 360;
            return (int)Math.Round(Direction);
        }

        // 한 (기울기,방위각) 키의 8760시간을 훑어 월평균 W/m²로 접는다 — Run_Climate_Envelope()와
        // Run_Climate_RESystem() 양쪽에서 씀.
        private static double[] Cal_ItotMonthly(int Degree, int Direction)
        {
            double[] dmth = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
            double[] monthly = new double[12];
            double[] monthly_dir = new double[12];
            double[] monthly_dif = new double[12];
            int hour = 0; // 0~8759시간을 1월부터 순서대로 훑는 절대 시간 인덱스

            for (int mth = 0; mth < 12; mth++)
            {
                for (int d = 0; d < dmth[mth]; d++)
                {
                    for (int h = 0; h < 24; h++)
                    {
                        monthly[mth] += Climate.Cal_Itot(Degree, Direction, hour);
                        monthly_dir[mth] += Climate.Idir_tot;
                        monthly_dif[mth] += Climate.Idif_tot;
                        hour = hour + 1;
                    }
                }
                int hoursInMonth = (int)dmth[mth] * 24; // 이 달의 시간 개수
                monthly[mth] = monthly[mth] / hoursInMonth; // 이 시점까지는 누적합 — 시간수로 나눠 평균으로 바꿈
                monthly_dir[mth] = monthly_dir[mth] / hoursInMonth;
                monthly_dif[mth] = monthly_dif[mth] / hoursInMonth;
            }

            Idir_mth[(Degree, Direction)] = monthly_dir;
            Idif_mth[(Degree, Direction)] = monthly_dif;
            return monthly;
        }

        // 표면별(β,γ) Itot 월별 캐시 — ZoneEnvelope_3D의 (기울기,방위각) 조합이나 지역/위도/경도가
        // 마지막으로 채웠을 때와 같으면 재계산 없이 스킵. Run_Climate()를 통해 계산 버튼/화면저장마다
        // 불리지만, 실제 8760시간 재계산은 3D 형상이나 대지가 바뀌었을 때만 일어남.
        private static void Run_Climate_Envelope()
        {
            string[][] rows = Program.DB.querySQL(DB.type.ProjDB, "SELECT DISTINCT 기울기,방위각 FROM ZoneEnvelope_3D");

            HashSet<(int Degree, int Direction)> currentKeys = new HashSet<(int, int)>();
            for (int i = 0; i < rows.Length; i++)
            {
                int Degree = (int)Math.Round(Program.UTIL.ToDoubleOrZero(rows[i][0]));
                int Direction = ConvertDirectionAngle(Program.UTIL.ToDoubleOrZero(rows[i][1]));
                currentKeys.Add((Degree, Direction));
            }

            if (currentKeys.SetEquals(Itot_mth.Keys)) return; // 지역이 바뀌었으면 Run_Climate_Site()가 이미 Itot_mth를 비워놓음

            Itot_mth.Clear();
            Idir_mth.Clear();
            Idif_mth.Clear();

            var keys = currentKeys.ToArray();
            for (int k = 0; k < keys.Length; k++)
            {
                Itot_mth[keys[k]] = Cal_ItotMonthly(keys[k].Degree, keys[k].Direction);
            }
        }

        // SolarTherm_Form 등 설비 화면은 ZoneEnvelope_3D와 무관하게 방위를 9방위 단어(남/동/서/북/
        // 남동/남서/북동/북서/수평)로 저장함 — 각도가 아니므로 ConvertDirectionAngle()이 아니라
        // 이 단어→γic 변환을 거침. Run_Climate_RESystem()이 캐시 채운 뒤 호출부가 Itot_mth를 직접
        // 조회할 때도 같은 키를 만들어야 해서 공개 메서드로 뺌.
        public static int ConvertDirectionWord(string Direction)
        {
            int Direction_angle = 0; //수평
            if (Direction == "남") Direction_angle = 0;
            if (Direction == "남동") Direction_angle = 45;
            if (Direction == "동") Direction_angle = 90;
            if (Direction == "북동") Direction_angle = 135;
            if (Direction == "북") Direction_angle = 180;
            if (Direction == "북서") Direction_angle = -135;
            if (Direction == "서") Direction_angle = -90;
            if (Direction == "남서") Direction_angle = -45;
            return Direction_angle;
        }

        // (Degree,Direction) 키가 Itot_mth에 없으면 계산해서 채워둠 — 값 자체는 호출부가
        // CALC.Itot_mth.GetValueOrDefault((Degree, CALC.ConvertDirectionWord(Direction)))로 직접 조회.
        public static void Run_Climate_RESystem(int Degree, int Direction_angle)
        {
            if (!Run_Climate_Site()) return;

            if (!Itot_mth.ContainsKey((Degree, Direction_angle)))
            {
                Itot_mth[(Degree, Direction_angle)] = Cal_ItotMonthly(Degree, Direction_angle);
            }

        }
        public static bool Run_Zone()
        {
            Program.DB.deleteTable(DB.type.ProjDB, "Zone_LightResult");
            Program.DB.initTable(DB.type.ProjDB, "Zone_LightResult");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_52016_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_52016_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_Envelope_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_Envelope_Result");
            Cal_Qb();

            Program.DB.saveProject();

            return true;
        }
        public static bool Run_AHU()
        {
            Program.DB.deleteTable(DB.type.ProjDB, "Zone_LightResult");
            Program.DB.initTable(DB.type.ProjDB, "Zone_LightResult");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_52016_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_52016_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_Envelope_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_Envelope_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "AHUSystem_Result");
            Program.DB.initTable(DB.type.ProjDB, "AHUSystem_Result");


            string[][] NowProjNum = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");


            Cal_Qb();
            Cal_Qahu(NowProjNum[0][0]);
            Program.DB.saveProject();


            return true;
        }
        public static bool Run_All()
        {
            Program.DB.deleteTable(DB.type.ProjDB, "Zone_LightResult");
            Program.DB.initTable(DB.type.ProjDB, "Zone_LightResult");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_52016_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_52016_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "Zone_Envelope_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_Envelope_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "AHUSystem_Result");
            Program.DB.initTable(DB.type.ProjDB, "AHUSystem_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "DHWSystem_Result");
            Program.DB.initTable(DB.type.ProjDB, "DHWSystem_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "HeatingSystem_Result");
            Program.DB.initTable(DB.type.ProjDB, "HeatingSystem_Result");

           Program.DB.deleteTable(DB.type.ProjDB, "CoolingSystem_Result");
           Program.DB.initTable(DB.type.ProjDB, "CoolingSystem_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "WindPower_Result");
            Program.DB.initTable(DB.type.ProjDB, "WindPower_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "FinalEnergy_Result");
           Program.DB.initTable(DB.type.ProjDB, "FinalEnergy_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "RESystem_Result");
            Program.DB.initTable(DB.type.ProjDB, "RESystem_Result");

            string[][] NowProjNum = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");

            Clear_RESystems();
            Cal_Qb();
            Cal_Qahu(NowProjNum[0][0]);
            Heating_ce_zone_calc(NowProjNum[0][0]);
            Cal_Qfh_Prepare(NowProjNum[0][0]);
            Cal_Qfw_Prepare(NowProjNum[0][0]);
            Heating_DHW_RECalc(NowProjNum[0][0], NowProjNum[0][0]);
            Cal_Qfw(NowProjNum[0][0]);
            Cal_Qfh(NowProjNum[0][0]);
            Cal_Qfc(NowProjNum[0][0]);
            Final final1 = new Final(NowProjNum[0][0]);
            Cal_Qf(final1, NowProjNum[0][0]);
            RESystemCalc(NowProjNum[0][0]);
            PV_Save(NowProjNum[0][0]);
            WP_Save(NowProjNum[0][0]);
            Cal_Qf(null, NowProjNum[0][0]);

            Program.DB.saveProject();
            return true;
        }
        public static void Cal_Qb()
        {
            Save_q50(Cal_q50(Load_n50()));
            Save_dUtb_2D(Cal_dUtb_2D());

            Zone_Init();

            // 웜업 패스: 모든 존의 LoadData를 먼저 끝내고 Zone_bztu()(b_ztu/H_ztu_e/Inwall_f/
            // Slab_f 등 이 존 자기완결적 값들, zoneHC 포함)를 처리순서와 무관하게 채워둠 — 관류
            // ZTU 인접존 기여분(ZoneHT()), 환기 인접존 기여분 등 다른 존을 조회하는 계산이 어떤
            // 순서로 돌아도 안전하도록 함. LoadData류는 전부 이 존 자기 자신의 DB 값만 읽어서 다른
            // 존 상태에 의존하지 않으므로 여기서 한 번만 실행하고, 아래 본계산 루프에서는 다시
            // 부르지 않음. Zone_bztu()는 이 웜업 패스에서만 호출되고(아래 본계산의 ZoneHT()는 인접존
            // 조회 부분만 남아있어 Zone_bztu()를 다시 부르지 않음) 존당 정확히 한 번만 실행됨.
            for (int k = 0; k < zone.Count; k++)
            {
                Zone zone1 = (Zone)zone[k];
                ZoneLight zonelight1 = (ZoneLight)zonelight[k];
                Zone_LoadData(zone1, zonelight1);
                zone1.Zone_bztu();
                Zone_Warmup_Gain(zone1, zonelight1);
            }

            for (int k = 0; k < zone.Count; k++)
            {
                Zone zone1 = (Zone)zone[k];
                ZoneLight zonelight1 = (ZoneLight)zonelight[k];
                Zone_Calc(zone1, zonelight1);
                Zone_Save(zone1, zonelight1);
            }

            Cal_QDHU();
        }
        private static void Cal_Qahu(string ProjNum)
        {
            AHUs.Clear();
            string[][] Num = Program.DB.getValue(DB.type.ProjDB, "AHUSystem_Form", "번호,유형");
            if (Num.Length > 0)
            {
                int i = -1;
                while (++i < Num.Length)
                {
                    if (Num[i][1] == "공조기")
                    {
                        AHU Pre_AHU1 = new AHU(Num[i][0]);
                        AHUs[Num[i][0]] = Pre_AHU1;
                        AHUSystem_LaodData(Pre_AHU1, ProjNum);
                        AHUSystem_PreCalc(Pre_AHU1);
                    }
                    else
                    {
                        AHU Pre_HRV1 = new AHU(Num[i][0]);
                        AHUs[Num[i][0]] = Pre_HRV1;
                        HRV_LaodData(Pre_HRV1, ProjNum);
                        AHUSystem_PreCalc(Pre_HRV1);
                    }
                }
                Cal_Qb();
                AHUs.Clear();
                i = -1;
                while (++i < Num.Length)
                {
                    if (Num[i][1] == "공조기")
                    {
                        AHU Post_AHU1 = new AHU(Num[i][0]);
                        AHUs[Num[i][0]] = Post_AHU1;
                        AHUSystem_LaodData(Post_AHU1, ProjNum);
                        AHUSystem_PostCalc(Post_AHU1);
                        AHUSystem_PostSave(Post_AHU1);
                    }
                    else
                    {
                        AHU Post_HRV1 = new AHU(Num[i][0]);
                        AHUs[Num[i][0]] = Post_HRV1;
                        HRV_LaodData(Post_HRV1, ProjNum);
                        HRV_PostCalc(Post_HRV1);
                        HRV_PostSave(Post_HRV1);
                    }

                }
            }

        }
        public static void Cal_Qfh_Prepare(string ProjNum)
        {
            Heatings.Clear();
            string[][] HeatingNum = Program.DB.getValue(ProjNum, "HeatingSystem_Form", "번호");
            for (int i = 0; i < HeatingNum.Length; i++)
            {
                Heating Heating1 = new Heating(HeatingNum[i][0]);
                Heatings[HeatingNum[i][0]] = Heating1;
                Heating_LoadData(Heating1, ProjNum);
                Heating1.Calc_thrL();
                Heating1.Calc_beta_ce(ProjNum);
                Heating1.Calc_Qce(ProjNum);
                Heating1.Calc_beta_d();
                Heating1.Calc_Qd(ProjNum);
                Heating1.Calc_beta_s();
                Heating1.Calc_Qh_s(ProjNum);
                // 생산설비 계산 전에 신재생에서 사용할 공급요구량만 준비한다.
                for (int mth = 0; mth < 12; mth++)
                {
                    Heating1.Qh_outg[mth] = Heating1.Qhb_mth_sum[mth] + Heating1.Qh_ce[mth] + Heating1.Qh_d[mth] + Heating1.Qh_s[mth];
                    if (double.IsNaN(Heating1.Qh_outg[mth])) { Heating1.Qh_outg[mth] = 0; }
                }
            }
        }
        public static void Cal_Qfw_Prepare(string ProjNum)
        {
            DHWs.Clear();
            string[][] DHWNum = Program.DB.getValue(ProjNum, "DHWSystem_Form", "번호");
            for (int i = 0; i < DHWNum.Length; i++)
            {
                DHW DHW1 = new DHW(DHWNum[i][0]);
                DHWs[DHWNum[i][0]] = DHW1;
                DHW_LoadData(DHW1, ProjNum);
                DHW1.LoadCalc_Qd();
                DHW1.Calc_Qs(ProjNum);
                DHW1.LoadCalc_Pump(ProjNum);
            }
        }
        public static void Heating_DHW_RECalc(string HeatingProjNum, string DHWProjNum)
        {
            string[][] HeatingNum = Program.DB.getValue(HeatingProjNum, "HeatingSystem_Form", "번호");
            string[][] DHWNum = Program.DB.getValue(DHWProjNum, "DHWSystem_Form", "번호");
            // 공유 태양열을 양쪽에 반영한 뒤 급탕 전용 태양열을 계산한다.
            for (int i = 0; i < HeatingNum.Length; i++) { Heatings[HeatingNum[i][0]].LoadCalc_Solar(HeatingProjNum, DHWNum); }
            for (int i = 0; i < DHWNum.Length; i++) { DHWs[DHWNum[i][0]].LoadCalc_Solar(DHWProjNum); }
            // 모든 태양열을 차감한 부하로 연료전지를 계산한다.
            for (int i = 0; i < HeatingNum.Length; i++) { Heatings[HeatingNum[i][0]].LoadCalc_FC(HeatingProjNum, DHWNum); }
            for (int i = 0; i < DHWNum.Length; i++) { DHWs[DHWNum[i][0]].LoadCalc_FC(DHWProjNum); }
            // 모든 신재생을 차감한 잔여부하로 생산 부하율과 수온을 확정한다. DB 저장 시에는 재계산하지 않는다.
            for (int i = 0; i < HeatingNum.Length; i++) { Heatings[HeatingNum[i][0]].Calc_beta_gen(); }
        }
        public static void Cal_Qfh(string ProjNum)
        {
            string[][] HeatingNum = Program.DB.getValue(ProjNum, "HeatingSystem_Form", "번호");
            if (HeatingNum.Length > 0)
            {
                int i = -1;
                while (++i < HeatingNum.Length)
                {
                    Heating Heating1 = Heatings[HeatingNum[i][0]];
                    Heating_Calc(Heating1, ProjNum);
                    Heating_Save(Heating1);
                }
            }
        }
        public static void Cal_Qfc(string ProjNum)
        {
            Cooling_ce_zone_calc(ProjNum);
            Coolings.Clear();
            string[][] CoolingNum = Program.DB.getValue(DB.type.ProjDB, "CoolingSystem_Form", "번호");

            for (int i = 0; i < CoolingNum.Length; i++)
            {
                Cal_Cooling cc1 = new Cal_Cooling(CoolingNum[i][0]);
                Coolings[CoolingNum[i][0]] = cc1;
                Cooling_LoadData(cc1, ProjNum);
                Cooling_Calc(cc1, ProjNum);
                Cooling_Save(cc1);
            }
        }
        public static void Cal_Qfw(string ProjNum)
        {
            string[][] DHWNum = Program.DB.getValue(ProjNum, "DHWSystem_Form", "번호");
            if(DHWNum.Length > 0)
            {
                int i = -1;
                while(++i < DHWNum.Length)
                {
                    DHW DHW1 = DHWs[DHWNum[i][0]];
                    DHW_Calc(DHW1, ProjNum);
                    DHW_Save(DHW1);
                }
            }
        }
        private static void Cal_Qf(Final final1, string ProjNum)
        {
            if(final1 == null)
            {
                final1 = new Final(ProjNum);
                final1.Load_Heating_Final(ProjNum);
                final1.Load_Cooling_Final(ProjNum);
                final1.Load_DHW_Final(ProjNum);
                final1.Load_AHU_Final(ProjNum);
                Final_Calc(final1, ProjNum, true); // true는 두번째 계산, 신재생 분배 포함
                Save_RESystem(ProjNum);
                Final_Save(final1);
            }
            else
            {
                {
                    final1.Load_Heating_Final(ProjNum);
                    final1.Load_Cooling_Final(ProjNum);
                    final1.Load_DHW_Final(ProjNum);
                    final1.Load_AHU_Final(ProjNum);
                    Final_Calc(final1, ProjNum, false);// false는 첫번째 계산, 신재생 분배 미포함
                }
            }
        }
        #region 기밀

        public static double Load_n50()
        {
            double n50 = 0;
            string[][] Value = Program.DB.getValue(DB.type.ProjDB, "BUildingGeneral", "n50");
            if (Value.Length > 0 && Value[0][0] != "")
            {
                n50 = Program.UTIL.ToDoubleOrZero(Value[0][0]);
            }
            return n50;
        }
        public static double[] Cal_q50(double n50)
        {
            double Area_tot = 0; //직접외기 외피면적
            double Area_q50 = 0; // 면적 * q50 합산 
            double[] q50_element = new double[4];
            double CMH_tot = 0;
            double Volume_tot = 0;

            string[][] ZoneV = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "순바닥면적,천장고", "");
            if(ZoneV.Length > 0)
            {
                for(int a=0; a<ZoneV.Length; a++)
                {
                    Volume_tot += Program.UTIL.ToDoubleOrZero(ZoneV[a][0]) * Program.UTIL.ToDoubleOrZero(ZoneV[a][1]);
                }
                CMH_tot = n50 * Volume_tot;
            }


            //출입문5,창호3,외벽2,지붕2 
            q50_element[0] = 5;
            q50_element[1] = 3;
            q50_element[2] = 2;
            q50_element[3] = 2;

            string[][] ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "번호,외피유형,면적,구조체번호,커튼월부위", "");
            if (ZoneE.Length > 0)
            {
                string[][] ss;
                for (int n = 0; n < ZoneE.Length; n++)
                {
                    if (ZoneE[n][1] == "외부출입문")
                    {
                        ss = Program.DB.getValue(DB.type.ProjDB, "ConstructionDoor", "직접간접", "번호='" + ZoneE[n][3] + "'");
                        if (ss.Length > 0)
                        {
                            if (ss[0][0] == "직접외기")
                            {
                                Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                                Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[0];
                            }
                        }
                    }                   
                    else if (ZoneE[n][1] == "창호")
                    {
                        ss = Program.DB.querySQL(DB.type.ProjDB, "select a.직접간접 FROM ConstructionWindow AS a INNER JOIN SubWindow AS b ON a.번호 = b.상위창호번호 where b.번호 = '" + ZoneE[n][3] + "'");
                        if (ss.Length > 0)
                        {
                            if (ss[0][0] == "직접외기")
                            {
                                Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                                Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[1];
                            }
                        }
                    }
                    else if (ZoneE[n][1] == "커튼월창")
                    {
                        if (ZoneE[n][4] != "출입문부분")
                        {
                            Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                            Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[1];
                        }
                        else
                        {
                            Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                            Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[0];
                        }
                    }
                    else if (ZoneE[n][1] == "외벽")
                    {
                        ss = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "직접간접", "번호='" + ZoneE[n][3] + "'");
                        if (ss.Length > 0)
                        {
                            if (ss[0][0] == "직접외기" || ss[0][0] == "통기층")
                            {
                                Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                                Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[2];
                            }
                        }
                    }
                    else if (ZoneE[n][1] == "지붕")
                    {
                        ss = Program.DB.getValue(DB.type.ProjDB, "ConstructionRoof", "직접간접", "번호='" + ZoneE[n][3] + "'");
                        if (ss.Length > 0)
                        {
                            if (ss[0][0] == "직접외기" || ss[0][0] == "통기층")
                            {
                                Area_tot += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]);
                                Area_q50 += Program.UTIL.ToDoubleOrZero(ZoneE[n][2]) * q50_element[3];
                            }
                        }
                    }
                }
            }

            q50_element[0] = q50_element[0] * CMH_tot / Area_q50;
            q50_element[1] = q50_element[1] * CMH_tot / Area_q50;
            q50_element[2] = q50_element[2] * CMH_tot / Area_q50;
            q50_element[3] = q50_element[3] * CMH_tot / Area_q50;

            return q50_element;
        }

        private static void Save_q50(double[] q50_element)
        {
            string[][] 번호 = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");
            Program.DB.setValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트번호,출입문q50,창호q50,외벽q50,지붕q50",
                 "'" + 번호[0][0] + "','" + q50_element[0] + "','" + q50_element[1] + "','" + q50_element[2] + "','" + q50_element[3] + "'", "프로젝트번호");
        }

        public static double[] Cal_dUtb_2D()
        {
            double[] dUtb = new double[3]; //외벽, 지붕, 바닥 
            dUtb[0] = 0.15;
            dUtb[1] = 0.15;
            dUtb[2] = 0.15;
            
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호");
            if(프로젝트유형.Length >0)
            {
                if (프로젝트유형[0][0] =="1")
                {
                    dUtb[0] = 0.15;
                    dUtb[1] = 0.15;
                    dUtb[2] = 0.15;
                }
                else
                {
                    string[][] Check = Program.DB.getValue(DB.type.ProjDB, "ThermalBridge_3D", "선택열교, 열교길이");
                    double check_ =0; 
                    if(Check.Length > 0)
                    {
                        for(int a=0; a<Check.Length; a++)
                        {
                            if (Check[a][0] == null || Check[a][0] =="")
                            {
                                check_ += Program.UTIL.ToDoubleOrZero(Check[a][1]);
                            }
                        }
                        if(check_ >0)
                        {
                            string[][] check2 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "외벽dUtb,지붕dUtb,바닥dUtb");
                            if(check2.Length >0)
                            {

                            }
                            else
                            {
                                MessageBox.Show("접합부 열교를 입력하지 않아 내단열 기준 표준값 0.15로 검토됩니다.");
                                dUtb[0] = 0.15;
                                dUtb[1] = 0.15;
                                dUtb[2] = 0.15;
                            }
                            
                        }
                        else
                        {
                            dUtb[2] = 0.15;
                            double Qwall = 0, Qroof = 0;

                            //외벽
                            string[][] WTB_Length = Program.DB.getValue(DB.type.ProjDB, "ThermalBridge_3D", "번호,열교길이,선택열교", "substr(번호,1,3)='WTB'");
                            if (WTB_Length.Length > 0)
                            {
                                for (int a = 0; a < WTB_Length.Length; a++)
                                {
                                    string[][] Psi = Program.DB.getValue(DB.type.BaseDB_HCneed, "접합부열교", "값", "번호 ='" + WTB_Length[a][2] + "'");
                                    if (Psi.Length == 0) { Psi = Program.DB.getValue(DB.type.ProjDB, "User_TB", "값", "번호 ='" + WTB_Length[a][2] + "'"); }
                                    if (Psi.Length > 0)
                                    {
                                        Qwall += Program.UTIL.ToDoubleOrZero(WTB_Length[a][1]) * Program.UTIL.ToDoubleOrZero(Psi[0][0]);
                                    }
                                }
                            }
                            string[][] ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='외벽'");
                            if (ZoneE.Length > 0 && ZoneE[0][0] != "")
                            {
                                dUtb[0] = Qwall / Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }

                            //지붕
                            string[][] RTB_Length = Program.DB.getValue(DB.type.ProjDB, "ThermalBridge_3D", "번호,열교길이,선택열교", "substr(번호,1,3)='RTB'");
                            if (RTB_Length.Length > 0)
                            {
                                for (int a = 0; a < RTB_Length.Length; a++)
                                {
                                    string[][] Psi = Program.DB.getValue(DB.type.BaseDB_HCneed, "접합부열교", "값", "번호 ='" + RTB_Length[a][2] + "'");
                                    if (Psi.Length == 0) { Psi = Program.DB.getValue(DB.type.ProjDB, "User_TB", "값", "번호 ='" + RTB_Length[a][2] + "'"); }
                                    if (Psi.Length > 0)
                                    {
                                        Qroof += Program.UTIL.ToDoubleOrZero(RTB_Length[a][1]) * Program.UTIL.ToDoubleOrZero(Psi[0][0]);
                                    }
                                }
                            }
                            ZoneE = Program.DB.getValue(DB.type.ProjDB, "ZoneEnvelope_3D", "Sum(면적)", "외피유형='지붕'");
                            if (ZoneE.Length > 0 && ZoneE[0][0] != "")
                            {
                                dUtb[1] = Qroof / Program.UTIL.ToDoubleOrZero(ZoneE[0][0]);
                            }
                        }



                    }               
                }

            }
           
            return dUtb;
        }

        private static void Save_dUtb_2D(double[] dUtb)
        {
            string[][] 번호 = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");
            Program.DB.setValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트번호,외벽dUtb,지붕dUtb,바닥dUtb",
                 "'" + 번호[0][0] + "','" + dUtb[0] + "','" + dUtb[1] + "','" + dUtb[2] + "'", "프로젝트번호");
        }

        #endregion

        #region 요구량
        // 웜업 패스(Cal_Qb() 참고)가 모든 존의 b_ztu/zoneHC를 처리순서와 무관하게 먼저 채워두므로,
        // 더 이상 비냉난방/난방/냉방/냉난방 그룹별 순서를 강제할 필요가 없음 — DB 조회 순서 그대로
        // 존 객체를 생성.
        public static void Zone_Init()
        {
            zone.Clear(); zonelight.Clear();
            Zones.Clear(); ZoneLights.Clear();
            string[][] zones = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호,냉난방유무");
            for (int i = 0; i < zones.Length; i++)
            {
                ZoneLight zonelight1 = new ZoneLight(zones[i][0]);
                zonelight.Add(zonelight1);
                ZoneLights[zones[i][0]] = zonelight1;
                Zone zone1 = new Zone(zones[i][0]);
                zone.Add(zone1);
                Zones[zones[i][0]] = zone1;
            }
        }
        public static void Zone_LoadData(Zone zone1, ZoneLight zonelight1)
        {
            zonelight1.LoadData_LightGeneral();
            zonelight1.LoadData_LightSystem();
            zonelight1.LoadData_NaturalLight();
            zonelight1.LoadData_Renew();
            zone1.LoadData_ZoneGeneral();
            zone1.LoadData_Shade(zone1.ZoneNum);
            zone1.LoadData_q50();
            zone1.LoadData_dUtb_2D();
            zone1.LoadData_Ventil();
            zone1.LoadData_InWall();
            zone1.LoadData_SL();
            zone1.LoadData_Wall();
            zone1.LoadData_Roof();
            zone1.LoadData_Floor();
            zone1.LoadData_GWall();
            zone1.LoadData_Door();
            zone1.LoadData_Win();
            zone1.LoadData_CW();
        }
        public static void ZoneDHU_Init()
        {
            zoneDHU.Clear();
            ZoneDHUs.Clear();
            ZoneDHU.LoadClimate();
            string[][] zones = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호,냉난방유무");

            for (int i = 0; i < zones.Length; i++)
            {
                ZoneDHU zoneDHU1 = new ZoneDHU(Zones[zones[i][0]]);
                zoneDHU.Add(zoneDHU1);
                ZoneDHUs[zones[i][0]] = zoneDHU1;
            }
        }
        public static void ZoneDHU_LoadData()
        {
            for (int k = 0; k < zoneDHU.Count; k++)
            {
                ZoneDHU zoneDHU1 = (ZoneDHU)zoneDHU[k];
                zoneDHU1.LoadData();
            }
        }
        // 인접존 항이 실제 인접존의 직전시간 x_int_a를 참조하므로, idx 순서로 모든 존을
        // 한 시간씩 같이 계산해야 함(존 하나를 8760시간 다 끝내고 다음 존으로 넘어가면 안 됨).
        public static void ZoneDHU_Calc()
        {
            for (int idx = 0; idx < 8760; idx++)
            {
                for (int k = 0; k < zoneDHU.Count; k++)
                {
                    ((ZoneDHU)zoneDHU[k]).Cal_hourly(idx);
                }
            }
        }
        public static void Cal_QDHU()
        {
            ZoneDHU_Init();
            ZoneDHU_LoadData();
            ZoneDHU_Calc();
            ZoneDHU_Save();
        }
        private static void ZoneDHU_Save()
        {
            for (int k = 0; k < zoneDHU.Count; k++)
            {
                ZoneDHU zoneDHU1 = (ZoneDHU)zoneDHU[k];
                for (int mth = 0; mth < 12; mth++)
                {
                    Program.DB.setValue(DB.type.ProjDB, "Zone_52016_Result",
                        "존번호,난방_냉방,월,Q_DHU_tot",
                        "'" + zoneDHU1.ZoneNum + "','냉방','" + (mth + 1).ToString() + "월','" + zoneDHU1.Q_DHU_mth[mth].ToString() + "'",
                        "존번호,난방_냉방,월");
                    Program.DB.setValue(DB.type.ProjDB, "Zone_52016_Result", "존번호,난방_냉방,월,Q_HU_tot", "'" + zoneDHU1.ZoneNum + "','난방','" + (mth + 1).ToString() + "월','" + zoneDHU1.Q_HU_mth[mth].ToString() + "'", "존번호,난방_냉방,월"); //가습 에너지요구량은 난방 행에 저장
                }
            }
        }
        // 웜업 패스에서 모든 존에 대해 먼저 실행돼야 함 — 조명/일사/내부발열 중 "인접 ZTU 배분 전"
        // 자기 몫(투명·불투명 일사와 천공 복사, QI_own)까지만 계산. 인접존이 어떤 순서로 계산되든 이 값들을 안전하게
        // 참조할 수 있어야 Qstr_ztu()/QI_ztu()(본계산에서 호출)가 순서 무관하게 정확함.
        // Cal_Qb()/Cal_Alt.cs/Cal_Rule.cs/Cal_Optimal.cs 전부 "재로드+Zone_bztu()" 웜업 루프 뒤에
        // 이 함수를 호출해야 함(4곳 전부 동일 구조).
        public static void Zone_Warmup_Gain(Zone zone1, ZoneLight zonelight1)
        {
            zonelight1.Calc_time();
            zonelight1.Calc_Facade_general();
            zonelight1.Calc_Facade_shade();
            zonelight1.Calc_Facade_FDS();
            zonelight1.Calc_Facade_FD();
            zonelight1.Calc_Roof_general();
            zonelight1.Calc_Roof_FDS();
            zonelight1.Calc_Roof_FD();
            zonelight1.Calc_Sunlight_SCW();
            zonelight1.Calc_Sunlight_Pj_SC();
            zonelight1.Calc_kWh();

            zone1.ZoneQStr_Win();
            zone1.ZoneQStr_CW_own();
            // ZTU 일사 배분에는 불투명 외피와 천공 복사도 필요하므로 모든 존에서 먼저 확정한다.
            zone1.ZoneQSop();
            zone1.ZoneQI_L();
            zone1.ZoneQI_own();
        }
        public static void Zone_Calc(Zone zone1, ZoneLight zonelight1)
        {
            zone1.ZoneHT();
            zone1.Zone_n50();
            zone1.ZoneHV();
            zone1.ZoneQT();
            zone1.ZoneQV();
            zone1.ZoneQStr_CW_finalize();
            zone1.ZoneQI_finalize();
            zone1.Zonetao();
            zone1.ZoneGamma1();
            zone1.Zonethetai();
            zone1.ZoneQT2();
            zone1.ZoneQV2();
            // C2 검토 결정: 2차 환기에서 기계환기 보정 H가 바뀔 수 있지만,
            // 시간상수는 1차 환기 H로 구한 값을 최종 이용계수에도 사용하는 근사로 유지한다.
            // 관류 H는 1·2차에서 동일하며, 2차 후 Zonetao()를 재호출하지 않는다.
            zone1.Zoneeta();
            zone1.ZoneQb();
            zone1.ZoneQmax();
        }
        private static void Zone_Save(Zone zone1, ZoneLight zonelight1)
        {
            String HC, WEWD, MTH;
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            for (int mth = 0; mth <= 11; mth++)
            {
                MTH = (mth + 1).ToString() + "월";

                Program.DB.setValue(DB.type.ProjDB, "Zone_LightResult", "프로젝트번호,프로젝트유형,번호,월," +
                    "ITr,IRD,ISh_Ish,Ish_In_At,Wi,Ish_GDF,Ish," +
                    "f_τeff_SNA,f_D,f_nearD,f_DCA,f_dclass,f_nearEm_SNA,f_fd_sna,f_fd_sa,f_nearEm_DC,f_fd_c,f_FDS,f_FD," +
                    "as_bs,hs_bs,hg_hw," +
                    "normal_ηR,saw_ηR,r_DSNA,r_DSA,r_dclass," +
                    "r_nearEm_FDS,r_fd_sna,r_fd_sa,r_nearEm_DC,r_fd_c,r_FDS,r_FD," +
                    "Sunlight_SCW,Sunlight_PjSC,Final_kWh,Aux_kWh,Prod_kWh,OutdoorLux",

                "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + zonelight1.ZoneNum + "','" + MTH + "','" +
                 zonelight1.Zone_ITr.ToString() + "','" + zonelight1.Zone_IRD.ToString() + "','" + zonelight1.Zone_Ish[mth].ToString() + "','" + zonelight1.Zone_Ish_In_At.ToString() + "','" + zonelight1.Zone_Wi.ToString() + "','" + zonelight1.Zone_Ish_GDF.ToString() + "','" + zonelight1.Zone_Calc_Ish[mth].ToString() + "','" +
                 zonelight1.Zone_τeff_SNA_j.ToString() + "','" + zonelight1.Zone_D[mth].ToString() + "','" + zonelight1.Zone_nearD[mth].ToString() + "','" + zonelight1.Zone_DCA[mth].ToString() + "','" + zonelight1.dclass[mth] + "','" + zonelight1.f_nearEm_SNA.ToString() + "','" + zonelight1.find_fd_sna[mth].ToString() + "','" + zonelight1.find_fd_sa[mth].ToString() + "','" + zonelight1.f_naerEm_DC.ToString() + "','" + zonelight1.find_fd_c[mth].ToString() + "','" + zonelight1.Zone_FDS[mth].ToString() + "','" + zonelight1.Zone_Facade_FD[mth].ToString() + "','" +
                 zonelight1.Zone_as_bs.ToString() + "','" + zonelight1.Zone_hs_bs.ToString() + "','" + zonelight1.Zone_hg_hw.ToString() + "','" +
                 zonelight1.find_normal_ηR.ToString() + "','" + zonelight1.find_saw_ηR.ToString() + "','" + zonelight1.Zone_Roof_DSNA.ToString() + "','" + zonelight1.Zone_Roof_DSA.ToString() + "','" + zonelight1.roof_dclass + "','" +
                 zonelight1.r_nearEm_FDS.ToString() + "','" + zonelight1.find_roof_fd_sna.ToString() + "','" + zonelight1.find_roof_fd_sa.ToString() + "','" + zonelight1.r_nearEm_DC.ToString() + "','" + zonelight1.find_roof_fd_c.ToString() + "','" + zonelight1.Zone_Roof_FDS[mth].ToString() + "','" + zonelight1.Zone_Roof_FD[mth].ToString() + "','" +
                 zonelight1.Zone_Sunlight_SCW[mth].ToString() + "','" + zonelight1.Zone_Sunlight_PjSC[mth].ToString() + "','" + zonelight1.Zone_Final_kWh[mth].ToString()
                 + "','" + zonelight1.Zone_AuxLight[mth].ToString() + "','" + zonelight1.Zone_Prodlight[mth].ToString() + "','" + zonelight1.Zone_Lux[mth].ToString() + "'", "번호,월");
            }

            //[난방/냉방,비이용일/이용일,mth] = [h/c,we/wd,mth]=[0/1,0/1,12]
            for (int hc = 0; hc <= 1; hc++)
            {
                if (hc == 0)
                {
                    HC = "난방";
                }
                else
                {
                    HC = "냉방";
                }

                for (int mth = 0; mth <= 11; mth++)
                {
                    MTH = (mth + 1).ToString() + "월";

                    Program.DB.setValue(DB.type.ProjDB, "Zone_52016_Result",
                        "프로젝트번호,존번호,난방_냉방,월,존이름,순바닥면적,Qb_mth,Qb_a,Q_max,theta_i,theta_e,dwd_mth,Q_DHU_tot," +
                        "HT_tot,HT_InWall,HT_Slab,HT_Wall,HT_Roof,HT_Floor,HT_GWall,HT_Door,HT_Win,HT_CW,HT_TB_tot," +
                        "HV_tot,HV_inf,HV_win,HV_z,HV_mech,H_tot,tao,nmech,nz,ninf,nwin," +
                        "QTsink_tot,QTsink_Wall,QTsink_Roof,QTsink_Floor,QTsink_GWall,QTsink_Door,QTsink_Win,QTsink_CW,QTsink_Inwall,QTsink_Slab,QTsink_TB," +
                        "QVsink_tot,QV_inf_sink,QV_win_sink,QV_z_sink,QV_mech_sink," +
                        "QS_rad_tot,QS_rad_Wall,QS_rad_Roof,QS_rad_Door,QS_rad_CW_p,QS_rad_Win,QS_rad_CW," +
                        "QSopsource_tot,QSopsource_Wall,QSopsource_Roof,QSopsource_Door,QSopsource_CW_p," +
                        "QStr_tot,QStr_own,QStr_Win,QStr_CW,QStr_Win_ztu,QStr_CW_ztu,QSopsource_ztu,QS_rad_ztu,QI_tot,QI_own,QI_L,QI_P,QI_fac,QI_Humidity," +
                        "Qsink,Qsource,gamma,a,eta,Q_fan",
                        "'" + 프로젝트유형[0][1] + "','" + zone1.ZoneNum + "','" + HC + "','" + MTH + "','" +
                        zone1.zoneName + "','" + zone1.zoneArea.ToString() + "','" + zone1.Qb_mth[hc, mth].ToString() + "','" +
                        zone1.Qb_a[hc].ToString() + "','" + zone1.Q_max[hc].ToString() + "','" + zone1.theta_i[hc, mth].ToString() + "','" +
                        zone1.theta_e[mth].ToString() + "','" + zone1.dwd_mth[mth].ToString() + "','0','" +
                        zone1.Zone_HT_tot[hc].ToString() + "','" + zone1.Zone_HT_Inwall[hc].ToString() + "','" + zone1.Zone_HT_Slab[hc].ToString() + "','" +
                        zone1.Zone_HT_Wall.ToString() + "','" + zone1.Zone_HT_Roof.ToString() + "','" + zone1.Zone_HT_Floor.ToString() + "','" +
                        zone1.Zone_HT_GWall.ToString() + "','" + zone1.Zone_HT_Door.ToString() + "','" + zone1.Zone_HT_Win.ToString() + "','" +
                        zone1.Zone_HT_CW.ToString() + "','" + zone1.Zone_HT_TB_tot.ToString() + "','" + zone1.Zone_HV_tot[hc, mth].ToString() + "','" +
                        zone1.Zone_HV_inf.ToString() + "','" + zone1.Zone_HV_win.ToString() + "','" + zone1.Zone_HV_z[hc].ToString() + "','" +
                        zone1.Zone_HV_mech[hc, mth].ToString() + "','" + zone1.Zone_H_tot[hc, mth].ToString() + "','" + zone1.tao[hc, mth].ToString() + "','" +
                        zone1.nmech.ToString() + "','" + zone1.nz.ToString() + "','" + zone1.ninf.ToString() + "','" + zone1.nwin.ToString() + "','" +
                        zone1.QTsink_tot[hc, mth].ToString() + "','" + zone1.QTsink_Wall[hc, mth].ToString() + "','" + zone1.QTsink_Roof[hc, mth].ToString() + "','" +
                        zone1.QTsink_Floor[hc, mth].ToString() + "','" + zone1.QTsink_GWall[hc, mth].ToString() + "','" + zone1.QTsink_Door[hc, mth].ToString() + "','" +
                        zone1.QTsink_Win[hc, mth].ToString() + "','" + zone1.QTsink_CW[hc, mth].ToString() + "','" + zone1.QTsink_Inwall[hc, mth].ToString() + "','" +
                        zone1.QTsink_Slab[hc, mth].ToString() + "','" + zone1.QTsink_TB[hc, mth].ToString() + "','" + zone1.QVsink_tot[hc, mth].ToString() + "','" +
                        zone1.QV_inf_sink[hc, mth].ToString() + "','" + zone1.QV_win_sink[hc, mth].ToString() + "','" + zone1.QV_z_sink[hc, mth].ToString() + "','" +
                        zone1.QV_mech_sink[hc, mth].ToString() + "','" + zone1.QS_rad_tot[hc, mth].ToString() + "','" + zone1.QS_rad_Wall[mth].ToString() + "','" +
                        zone1.QS_rad_Roof[mth].ToString() + "','" + zone1.QS_rad_Door[mth].ToString() + "','" + zone1.QS_rad_CW_p[mth].ToString() + "','" +
                        zone1.QS_rad_Win[hc, mth].ToString() + "','" + zone1.QS_rad_CW[hc, mth].ToString() + "','" + zone1.QSopsource_tot[hc, mth].ToString() + "','" +
                        zone1.QSopsource_Wall[mth].ToString() + "','" + zone1.QSopsource_Roof[mth].ToString() + "','" + zone1.QSopsource_Door[mth].ToString() + "','" +
                        zone1.QSopsource_CW_p[mth].ToString() + "','" + zone1.QStr_tot[hc, mth].ToString() + "','" + zone1.QStr_own[hc, mth].ToString() + "','" +
                        zone1.QStr_Win[hc, mth].ToString() + "','" + zone1.QStr_CW[hc, mth].ToString() + "','" + zone1.QStr_Win_ztu[hc, mth].ToString() + "','" + zone1.QStr_CW_ztu[hc, mth].ToString() + "','" + zone1.QSopsource_ztu[hc, mth].ToString() + "','" + zone1.QS_rad_ztu[hc, mth].ToString() + "','" + zone1.QI_tot[hc, mth].ToString() + "','" +
                        zone1.QI_own[hc, mth].ToString() + "','" + zone1.QI_L[hc, mth].ToString() + "','" + zone1.QI_P[mth].ToString() + "','" +
                        zone1.QI_fac[mth].ToString() + "','" + zone1.QI_Humidity[mth].ToString() + "','" + zone1.Qsink[hc, mth].ToString() + "','" +
                        zone1.Qsource[hc, mth].ToString() + "','" + zone1.gamma[hc, mth].ToString() + "','" + zone1.a[hc, mth].ToString() + "','" +
                        zone1.eta[hc, mth].ToString() + "','" + zone1.Q_fan[mth].ToString() + "'",
                        "프로젝트번호,존번호,난방_냉방,월");


                }
            }

        }
        #endregion

        #region 공조
        public static void AHUSystem_LaodData(AHU AHU1, string ProjNum)
        {
            AHU1.Load_Climate();
            AHU1.Load_ZoneData(ProjNum);
            AHU1.Load_GeneralData(ProjNum);
            AHU1.Load_AHUData(ProjNum);
            AHU1.Load_DuctData(ProjNum);
            AHU1.Load_PrehData(ProjNum);
        }
        public static void HRV_LaodData(AHU HRV1, string ProjNum)
        {
            HRV1.Load_Climate();
            HRV1.Load_ZoneData(ProjNum);
            HRV1.Load_GeneralData(ProjNum);
            HRV1.Load_HRVData(ProjNum);
            HRV1.Load_DuctData(ProjNum);
            HRV1.Load_PrehData(ProjNum);
        }
        public static void AHUSystem_PreCalc(AHU AHU1)
        {
            AHU1.Cal_SASet();//
            AHU1.Cal_Duct();//덕트열손실량
            AHU1.Cal_DuctLoss_OA();
            AHU1.Cal_Preheating();//온도
            AHU1.Cal_DuctLoss_RA(); //온도만 계산함
            AHU1.Cal_HeatRecovery();
        }
        public static void AHUSystem_PostCalc(AHU AHU1)
        {
            AHU1.Cal_SASet();//
            AHU1.Cal_Duct();
            AHU1.Cal_DuctLoss_OA();
            AHU1.Cal_Preheating();
            AHU1.Cal_DuctLoss_RA();//온도만 계산함
            AHU1.Cal_HeatRecovery();
            AHU1.Cal_DuctLoss_EA();
            AHU1.Cal_DuctLoss_SA(); //RA덕트 열손실량을 포함하여 계산함
            AHU1.Cal_Qv_b();
            AHU1.Cal_CoilLoss();
            AHU1.Cal_Qstar_b();
            AHU1.Cal_Wfan();
            AHU1.Cal_Wpreh();
            AHU1.Cal_Wpreh_th();
            AHU1.Cal_W_HU();
            AHU1.Cal_W_ctrl();
            AHU1.Cal_W_hr();
            AHU1.Cal_Waux_tot();
        }
        public static void HRV_PostCalc(AHU HRV1)
        {
            HRV1.Cal_SASet();//
            HRV1.Cal_Duct();
            HRV1.Cal_DuctLoss_OA();
            HRV1.Cal_Preheating();
            HRV1.Cal_DuctLoss_RA();//온도만 계산함
            HRV1.Cal_HeatRecovery();
            HRV1.Cal_DuctLoss_EA();
            HRV1.Cal_DuctLoss_SA();//RA덕트 열손실량을 포함하여 계산함
            HRV1.Cal_Wfan();
            HRV1.Cal_Wpreh();
            HRV1.Cal_Wpreh_th();
            HRV1.Cal_Waux_tot();
        }
        private static void AHUSystem_PostSave(AHU AHU1)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            Program.DB.deleteValue(DB.type.ProjDB, "AHUSystem_Result", "번호='" + AHU1.AHUNum + "'And 프로젝트번호 ='" + 프로젝트유형[0][1] + "'");
            String MTH, 난방냉방;
            for (int hc = 0; hc <= 1; hc++)
            {
                for (int mth = 0; mth <= 11; mth++)
                {

                    if (hc == 0) { 난방냉방 = "난방"; } else { 난방냉방 = "냉방"; }
                    MTH = (mth + 1).ToString() + "월";
                    Program.DB.setValue(DB.type.ProjDB, "AHUSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                             "난방_냉방,월," +
                             "순공조요구량,공조요구량,공조소요량,급기팬보조에너지,배기팬보조에너지,가습보조에너지,프리히팅보조에너지,제어보조에너지,로터모터보조에너지," +
                             "theta_vmech,Vvmech," +
                             "theta_SA_prh,theta_OA_du,theta_RA_du,theta_SA_hr,theta_SA_du,X_iset," +
                             "X_SA_prh,X_SA_hr," +
                             "Vmin_tot,Qb_mth_tot,Qmax_tot,theta_iset_avg,dvmech_avg,tvmech_avg," +
                             "Q_gnd,Q_loss_OA_du,Q_loss_EA_du,Q_loss_SA_du,Q_loss_RA_du," +
                             "dtheta_prh,dtheta_du_OA,dtheta_du_RA,dtheta_hr,dtheta_du_EA,dtheta_du_SA," +
                             "flea_du,flea_ahu,fins_ahu,theta_defrost,theta_sur_nc,Hduct_OA,Hduct_RA,Hduct_EA,Hduct_SA",
                             "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + AHU1.AHUNum + "','" + 난방냉방 + "','" + MTH + "','" +
                             AHU1.Qv_b[hc, mth] + "','" + AHU1.Qstar_b[hc, mth] + "','" + AHU1.Qv_f[hc, mth] + "','" + AHU1.Ev_gen_fan_SA[mth] + "','" + AHU1.Ev_gen_fan_EA[mth] + "','" + AHU1.W_HU_aux[mth] + "','" + AHU1.Wv_aux_preh[mth] + "','" + AHU1.Wv_aux_ctrl[mth] + "','" + AHU1.Wv_aux_hr[mth] + "','" +
                             AHU1.theta_vmech[hc, mth] + "','" + AHU1.Vvmech[hc, mth] + "','" +
                             AHU1.theta_SA_prh[hc, mth] + "','" + AHU1.theta_OA_du[hc, mth] + "','" + AHU1.theta_RA_du[hc, mth] + "','" + AHU1.theta_SA_hr[hc, mth] + "','" + AHU1.theta_SA_du[hc, mth] + "','" + (hc == 0 ? AHU1.X_i_min : AHU1.X_i_max) + "','" +
                             AHU1.X_SA_prh[mth] + "','" + AHU1.X_SA_hr[hc, mth] + "','" +
                             AHU1.Vmin_tot + "','" + AHU1.Qb_mth_tot[hc, mth] + "','" + AHU1.Qmax_tot[hc] + "','" + AHU1.theta_i_set[hc] + "','" + AHU1.dvmechmth_avg[hc, mth] + "','" + AHU1.tvmech_avg[hc] + "','" +
                             AHU1.Q_gnd[mth] + "','" + AHU1.Q_loss_OA_du[hc, mth] + "','" + AHU1.Q_loss_EA_du[hc, mth] + "','" + AHU1.Q_loss_SA_du[hc, mth] + "','" + AHU1.Q_loss_RA_du[hc, mth] + "','" +
                             AHU1.dtheta_prh[mth] + "','" + AHU1.dtheta_du_OA[hc, mth] + "','" + AHU1.dtheta_du_RA[hc, mth] + "','" + AHU1.dtheta_hr[hc, mth] + "','" + AHU1.dtheta_du_EA[hc, mth] + "','" + AHU1.dtheta_du_SA[hc, mth] + "','" +
                             AHU1.flea_du + "','" + AHU1.flea_ahu + "','" + AHU1.fins_ahu + "','" + AHU1.theta_defrost + "','" + AHU1.theta_sur_nc[hc, mth] + "','" + AHU1.Hduct_OA[hc, mth] + "','" + AHU1.Hduct_RA[hc, mth] + "','" + AHU1.Hduct_EA[hc, mth] + "','" + AHU1.Hduct_SA[hc, mth]
                              + "'", "번호,난방_냉방,월");
                }
            }
        }
        private static void HRV_PostSave(AHU HRV1)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            String MTH, 난방냉방;
            for (int hc = 0; hc <= 1; hc++)
            {
                for (int mth = 0; mth <= 11; mth++)
                {
                    if (hc == 0) { 난방냉방 = "난방"; } else { 난방냉방 = "냉방"; }
                    MTH = (mth + 1).ToString() + "월";
                    Program.DB.setValue(DB.type.ProjDB, "AHUSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                             "난방_냉방,월," +
                             "순공조요구량,공조요구량,공조소요량,급기팬보조에너지,배기팬보조에너지,가습보조에너지,프리히팅보조에너지,제어보조에너지,로터모터보조에너지," +
                             "theta_vmech,Vvmech," +
                             "theta_SA_prh,theta_OA_du,theta_RA_du,theta_SA_hr,theta_SA_du,X_iset," +
                             "X_SA_prh,X_SA_hr," +
                             "Vmin_tot,Qb_mth_tot,Qmax_tot,theta_iset_avg,dvmech_avg,tvmech_avg," +
                             "Q_gnd,Q_loss_OA_du,Q_loss_EA_du,Q_loss_SA_du,Q_loss_RA_du," +
                             "dtheta_prh,dtheta_du_OA,dtheta_du_RA,dtheta_hr,dtheta_du_EA,dtheta_du_SA," +
                             "flea_du,flea_ahu,fins_ahu,theta_defrost,theta_sur_nc,Hduct_OA,Hduct_RA,Hduct_EA,Hduct_SA",
                             "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + HRV1.AHUNum + "','" + 난방냉방 + "','" + MTH + "','" +
                             HRV1.Qv_b[hc, mth] + "','" + HRV1.Qstar_b[hc, mth] + "','" + HRV1.Qv_f[hc, mth] + "','" + HRV1.Ev_gen_fan_SA[mth] + "','" + HRV1.Ev_gen_fan_EA[mth] + "','" + HRV1.W_HU_aux[mth] + "','" + HRV1.Wv_aux_preh[mth] + "','" + HRV1.Wv_aux_ctrl[mth] + "','" + HRV1.Wv_aux_hr[mth] + "','" +
                             HRV1.theta_vmech[hc, mth] + "','" + HRV1.Vvmech[hc, mth] + "','" +
                             HRV1.theta_SA_prh[hc, mth] + "','" + HRV1.theta_OA_du[hc, mth] + "','" + HRV1.theta_RA_du[hc, mth] + "','" + HRV1.theta_SA_hr[hc, mth] + "','" + HRV1.theta_SA_du[hc, mth] + "','" + (hc == 0 ? HRV1.X_i_min : HRV1.X_i_max) + "','" +
                             HRV1.X_SA_prh[mth] + "','" + HRV1.X_SA_hr[hc, mth] + "','" +
                             HRV1.Vmin_tot + "','" + HRV1.Qb_mth_tot[hc, mth] + "','" + HRV1.Qmax_tot[hc] + "','" + HRV1.theta_i_set[hc] + "','" + HRV1.dvmechmth_avg[hc, mth] + "','" + HRV1.tvmech_avg[hc] + "','" +
                             HRV1.Q_gnd[mth] + "','" + HRV1.Q_loss_OA_du[hc, mth] + "','" + HRV1.Q_loss_EA_du[hc, mth] + "','" + HRV1.Q_loss_SA_du[hc, mth] + "','" + HRV1.Q_loss_RA_du[hc, mth] + "','" +
                             HRV1.dtheta_prh[mth] + "','" + HRV1.dtheta_du_OA[hc, mth] + "','" + HRV1.dtheta_du_RA[hc, mth] + "','" + HRV1.dtheta_hr[hc, mth] + "','" + HRV1.dtheta_du_EA[hc, mth] + "','" + HRV1.dtheta_du_SA[hc, mth] + "','" +
                             HRV1.flea_du + "','" + HRV1.flea_ahu + "','" + HRV1.fins_ahu + "','" + HRV1.theta_defrost + "','" + HRV1.theta_sur_nc[hc, mth] + "','" + HRV1.Hduct_OA[hc, mth] + "','" + HRV1.Hduct_RA[hc, mth] + "','" + HRV1.Hduct_EA[hc, mth] + "','" + HRV1.Hduct_SA[hc, mth]
                              + "'", "번호,난방_냉방,월");
                }
            }

        }
        #endregion

        #region 난방
        public static void Heating_ce_zone_calc(string ProjNum)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            string[][] HeatingNum = Program.DB.getValue(ProjNum, "HeatingSystem_Form", "번호");
            int i = -1;
            String MTH;
            string[][] Zone = Program.DB.getValue(ProjNum, "ZoneGeneral_Form", "존번호,기존존", "냉난방유무 ='냉난방' OR 냉난방유무 = '난방'");

            while (++i < HeatingNum.Length)
            {
                if (Zone.Length > 0)
                {
                    for (int n = 0; n < Zone.Length; n++)
                    {
                        Zone zone = Program.CALC.getZone(Zone[n][0].ToString());
                        string[][] ce = Program.DB.getValue(ProjNum, "Heating_ce_Form", "번호,종류,가동시간,난방시스템,추가유형", "존번호 = '" + Zone[n][0] + "'");
                        double[] 가동비율 = new double[ce.Length];                   //(공급설비)번호,(공급설비종류)종류,(설치위치)추가유형
                        double 가동비율_tot = 0;

                        for (int a = 0; a < ce.Length; a++)
                        {
                            int separatorIndex = ce[a][0].IndexOf("_");
                            string equipmentNumber = separatorIndex > 0 ? ce[a][0].Substring(0, separatorIndex) : ce[a][0];
                            string[][] ce2 = Program.DB.getValue(ProjNum, "User_ce", "용량_난방", "번호='" + equipmentNumber + "'");
                            if (ce2.Length > 0 && ce2[0][0] != "")
                            {
                                가동비율[a] = Program.UTIL.ToDoubleOrZero(ce[a][2]) * Program.UTIL.ToDoubleOrZero(ce2[0][0]);
                                가동비율_tot += 가동비율[a];
                            }
                            else
                            {

                                가동비율[a] = Program.UTIL.ToDoubleOrZero(ce[a][2]) * zone.Q_max[0] / 1000;
                                가동비율_tot += 가동비율[a];
                            }
                        }

                        for (int a = 0; a < ce.Length; a++)
                        {
                            if (HeatingNum[i][0] == ce[a][3] && 가동비율_tot > 0)
                            {

                                Program.DB.setValue(DB.type.ProjDB, "Heating_ce_Form", "존번호,프로젝트유형,난방시스템,번호,부하율",
                            "'" + Zone[n][0] + "','" + 프로젝트유형[0][0] + "','"
                            + HeatingNum[i][0] + "','"
                            + ce[a][0] + "','"
                            + (가동비율[a] / 가동비율_tot) + "'", "존번호,난방시스템,번호");
                            }
                        }
                    }
                }
            }
        }

        public static void Heating_ce_zone_calc_Element(string ProjNum)
        {
            Program.DB.deleteTable(DB.type.ProjDB, "Heating_ce_Form_Element");
            Program.DB.initTable(DB.type.ProjDB, "Heating_ce_Form_Element");
            string[][] PostZone = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호,기존존", "");
            string[][] ce = Program.DB.getValue(ProjNum, "Heating_ce_Form", "번호,유형,구분,종류,난방시스템,추가유형,가동시간,부하율,존번호", "");
            if (ce.Length > 0 && PostZone.Length > 0)
            {
                for (int k = 0; k < PostZone.Length; k++)
                {
                    ArrayList existingZones = Split_(PostZone[k][1]);
                    double loadRatioTotal = 0;

                    for (int a = 0; a < ce.Length; a++)
                    {
                        if (existingZones.Contains(ce[a][8]))
                        {
                            string[][] value = Program.DB.getValue(ProjNum, "Zone_52016_Result", "Qb_a", "난방_냉방='난방' and 월='1월' and 존번호='" + ce[a][8] + "'");
                            if (value.Length > 0)
                            {
                                loadRatioTotal += Program.UTIL.ToDoubleOrZero(value[0][0]) * Program.UTIL.ToDoubleOrZero(ce[a][7]);
                            }
                        }
                    }

                    if (loadRatioTotal <= 0)
                    {
                        continue;
                    }

                    for (int a = 0; a < ce.Length; a++)
                    {
                        if (existingZones.Contains(ce[a][8]))
                        {
                            string[][] value = Program.DB.getValue(ProjNum, "Zone_52016_Result", "Qb_a", "난방_냉방='난방' and 월='1월' and 존번호='" + ce[a][8] + "'");
                            if (value.Length > 0)
                            {
                                double loadRatio = Program.UTIL.ToDoubleOrZero(value[0][0]) * Program.UTIL.ToDoubleOrZero(ce[a][7]) / loadRatioTotal;
                                if (loadRatio > 0)
                                {
                                    value = Program.DB.getValue(DB.type.ProjDB, "Heating_ce_Form_Element", "부하율", "존번호='" + PostZone[k][0] + "' and 난방시스템='" + ce[a][4] + "' and 번호='" + ce[a][0] + "'");
                                    if (value.Length > 0)
                                    {
                                        loadRatio += Program.UTIL.ToDoubleOrZero(value[0][0]);
                                    }
                                    Program.DB.setValue(DB.type.ProjDB, "Heating_ce_Form_Element",
                                        "존번호,난방시스템,유형,구분,종류,번호,추가유형,가동시간,부하율",
                                        "'" + PostZone[k][0] + "','" + ce[a][4] + "','" + ce[a][1] + "','" + ce[a][2] + "','" + ce[a][3] + "','" + ce[a][0] + "','" + ce[a][5] + "','" + ce[a][6] + "','" + loadRatio + "'",
                                        "존번호,난방시스템,번호");
                                }
                            }
                        }
                    }
                }
            }
        }



        private static ArrayList Split_(String nonSplit)
        {
            ArrayList split = new ArrayList();
            if (nonSplit != null)
            {
                if (nonSplit.Contains('+'))
                {
                    string[] token = nonSplit.Split('+');
                    split.Clear();
                    for (int i = 0; i < token.Length; i++)
                    {
                        split.Add(token[i]);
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
        public static void Heating_LoadData(Heating Heating1, string ProjNum)
        {
            Heating1.Load_Zonedata(ProjNum);
            Heating1.Load_AHUdata(ProjNum); 
            Heating1.Cal_Zone_Qmax_(ProjNum);
            Heating1.Cal_Zone_Qavg_();
            Heating1.Load_HeatingGeneral(ProjNum);
            Heating1.Load_Boiler_general(ProjNum);
            Heating1.Load_Solar_general(ProjNum);
            Heating1.Load_FC_general(ProjNum);
            Heating1.Load_PumpData(ProjNum);
            Heating1.Load_ceData(ProjNum);
            Heating1.Load_StorageData(ProjNum);
            Heating1.Load_DistributionData(ProjNum);
            Heating1.Load_AirHP_general(ProjNum);
            Heating1.Load_GroundHP_general(ProjNum);
            Heating1.Load_GWHP_general(ProjNum);
            Heating1.Load_ABS_general(ProjNum);
            Heating1.Load_DH_general(ProjNum);
            Heating1.Load_ce(ProjNum);
        }
        public static void Heating_Calc(Heating Heating1,string ProjNum)
        {
            // 부하 준비와 신재생 적용 후 남은 난방 부하를 계산한다.
            Heating1.LoadCalc_Boiler(ProjNum);
            Heating1.LoadCalc_AirHP(ProjNum);
            Heating1.LoadCalc_GroundHP(ProjNum);
            Heating1.LoadCalc_GWHP(ProjNum);
            Heating1.LoadCalc_ABS(ProjNum);
            Heating1.LoadCalc_DH(ProjNum);
            Heating1.Calc_SourcePumps(ProjNum);
            Heating1.nan();
        }
        public static void Heating_Save(Heating Heating1)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            for (int mth = 0; mth <= 11; mth++)
            {

                string MTH = (mth + 1).ToString() + "월";
                Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                         "월," +
                         " Qhb_mth_sum, Qh_max_sum,Qh_a_sum,th_op_day_avg, theta_i_h_set_avg,th_avg,dop_mth_avg," +
                         "thrL,thrL_day,dhrB,fLNA,fLwe," +
                         "beta_h_ce,beta_h_d,beta_h_s,beta_h_gen," +
                         "theta_av_ce,theta_av_d,theta_av_s,theta_av_gen," +
                         "dtheta_ce,dtheta_d,dtheta_s,dtheta_gen," +
                         "dtheta_ce1,dtheta_ce2,Qs_po_day,Vs," +
                         "Qh_gen_day,Pgen_Pn,Pgen_Pint,Pgen_P0,eta_gen_Pn,eta_gen_Pint," +
                         "fpint_Air,Qh_outg_sngminus7,Qh_outg_sng2,Qh_outg_sng7,COPminus7,COP2,COP7," +
                         "Qh_ce,Qh_d,Qh_s,Qh_gen,Qh_outg,Qh_f," +
                         "Wh_ce,Wh_d,Wh_s,Wh_g,연료",
                         "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + Heating1.HeatingNum + "','" + MTH + "','" +
                          Heating1.Qhb_mth_sum[mth] + "','" + Heating1.Qh_max_sum + "','" + Heating1.Qh_a_sum + "','" + Heating1.th_op_day_avg + "','" + Heating1.theta_i_h_set_avg + "','" + Heating1.th_avg[mth] + "','" + Heating1.dop_mth_avg[mth] + "','" +
                          Heating1.thrL[mth] + "','" + Heating1.thrL_day[mth] + "','" + Heating1.dhrB[mth] + "','" + Heating1.fLNA[mth] + "','" + Heating1.fLwe[mth] + "','" +
                          Heating1.beta_h_ce[mth] + "','" + Heating1.beta_h_d[mth] + "','" + Heating1.beta_h_s[mth] + "','" + Heating1.beta_h_gen[mth] + "','" +
                          Heating1.theta_av_ce[mth] + "','" + Heating1.theta_av_d[mth] + "','" + Heating1.theta_av_s[mth] + "','" + Heating1.theta_av_gen[mth] + "','" +
                          Heating1.dtheta_ce[mth] + "','" + Heating1.dtheta_d[mth] + "','" + Heating1.dtheta_s[mth] + "','" + Heating1.dtheta_gen[mth] + "','" +
                          Heating1.dtheta_ce1 + "','" + Heating1.dtheta_ce2 + "','" + Heating1.Qs_po_day + "','" + Heating1.Vs + "','" +
                          Heating1.Qh_gen_day[mth] + "','" + Heating1.Pgen_Pn[mth] + "','" + Heating1.Pgen_Pint[mth] + "','" + Heating1.Pgen_P0[mth] + "','" + Heating1.eta_gen_Pn[mth] + "','" + Heating1.eta_gen_Pint[mth] + "','" +
                          Heating1.fpint[mth] + "','" + Heating1.Qh_outg_sng[0, mth] + "','" + Heating1.Qh_outg_sng[1, mth] + "','" + Heating1.Qh_outg_sng[2, mth] + "','" + Heating1.COPpint[0, mth] + "','" + Heating1.COPpint[1, mth] + "','" + Heating1.COPpint[2, mth] + "','" +
                          Heating1.Qh_ce[mth] + "','" + Heating1.Qh_d[mth] + "','" + Heating1.Qh_s[mth] + "','" + Heating1.Qh_gen[mth] + "','" + Heating1.Qh_outg[mth] + "','" + Heating1.Qh_f[mth] + "','" +
                          Heating1.Wh_ce[mth] + "','" + Heating1.Wh_d[mth] + "','" + Heating1.Wh_s[mth] + "','" + Heating1.Wh_g[mth] + "','" + Heating1.Carrier
                          + "'", "번호,월"); ;
                Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                       "월," +
                       "Qh_sol",
                       "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + Heating1.HeatingNum + "','" + MTH + "','" +
                        Heating1.Qh_sol[mth]
                        + "'", "번호,월"); ;
                Program.DB.setValue(DB.type.ProjDB, "HeatingSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                      "월," +
                      "Qhb_z,Qh_ce_z,Qh_d_z,Qh_s_z,Qh_outg_z," +
                      "Qhb_ahu,Qh_ce_ahu,Qh_d_ahu,Qh_s_ahu,Qh_outg_ahu",
                      "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + Heating1.HeatingNum + "','" + MTH + "','" +
                      Heating1.Qhb_z[mth]+ "','" + Heating1.Qh_ce_z[mth] + "','" + Heating1.Qh_d_z[mth] + "','" + Heating1.Qh_s_z[mth] + "','" + Heating1.Qh_outg_z[mth]  + "','" +
                      Heating1.Qhb_ahu[mth] + "','" + Heating1.Qh_ce_ahu[mth] + "','" + Heating1.Qh_d_ahu[mth] + "','" + Heating1.Qh_s_ahu[mth] + "','" + Heating1.Qh_outg_ahu[mth]
                       + "'", "번호,월");
               
            }
        }
        #endregion
        #region 냉방 
        public static void Cooling_LoadData(Cal_Cooling cc1, string ProjNum)
        {
            cc1.Load_Generator(ProjNum);
            cc1.Load_StoragePump(ProjNum);
            cc1.Load_공급설비(ProjNum);
            
            cc1.Load_CoolingZone(ProjNum);
            cc1.Load_CoolingAHU(ProjNum);
            cc1.Cooling_CE_Zone(ProjNum);
        }
        public static void Cooling_Calc(Cal_Cooling cc1, string ProjNum)
        { 
            //냉방 설비 종합
            cc1.Generator_Sum();
            //공급설비 기준 부하율 반영
            cc1.Find_Climate(ProjNum);
            //냉방존과 공조존을 합치기
           
            //최대부하,연간요구량,일일작동시간, 면적
            cc1.Cal_ZoneAhu(ProjNum);
            //냉방존
            cc1.Cal_Zone(ProjNum);
            //공조존         
            cc1.Cal_Ahu(ProjNum);
            //계산시작
            cc1.Cal_Load();
            //에너지소요량 계산
            cc1.Cal_CS(ProjNum);
            //보조설비에너지소요량 계산
            cc1.Cal_AuxSum(ProjNum);

        }
        public static void Cooling_ce_zone_calc(string ProjNum)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            string[][] Num = Program.DB.getValue(ProjNum, "CoolingSystem_Form", "번호");
            int i = -1;
            String MTH;
            string[][] Zone = Program.DB.getValue(ProjNum, "ZoneGeneral_Form", "존번호,기존존", "냉난방유무 ='냉난방' OR 냉난방유무 = '냉방'");

            while (++i < Num.Length)
            {
                if (Zone.Length > 0)
                {
                    for (int n = 0; n < Zone.Length; n++)
                    {
                        Zone zone = Program.CALC.getZone(Zone[n][0].ToString());
                        string[][] ce = Program.DB.getValue(ProjNum, "Cooling_ce_Form", "공급설비,공급설비종류,가동시간,냉방시스템", "존번호 = '" + Zone[n][0] + "'");
                        double[] 가동비율 = new double[ce.Length];
                        double 가동비율_tot = 0;
                        double[] 용량 = new double[ce.Length]; double[] 소비전력 = new double[ce.Length];
                        for (int a = 0; a < ce.Length; a++)
                        {
                            string[][] ce2 = Program.DB.getValue(ProjNum, "User_ce", "용량_냉방,소비전력_냉방", "번호='" + ce[a][0].Substring(0, 4) + "'");
                            if (ce2[0][0] != "" && Program.UTIL.ToDoubleOrZero(ce2[0][0]) > 0)
                            {
                                용량[a] = Program.UTIL.ToDoubleOrZero(ce2[0][0]);
                                if (ce2[0][1] != "")
                                {
                                    소비전력[a] = Program.UTIL.ToDoubleOrZero(ce2[0][1]);
                                }
                                가동비율[a] = Program.UTIL.ToDoubleOrZero(ce[a][2]) * Program.UTIL.ToDoubleOrZero(ce2[0][0]);
                                가동비율_tot += 가동비율[a];
                            }
                            else
                            {
                                if (ce2[0][1] != "")
                                {
                                    소비전력[a] = Program.UTIL.ToDoubleOrZero(ce2[0][1]);
                                }
                                가동비율[a] = Program.UTIL.ToDoubleOrZero(ce[a][2]) * zone.Q_max[1] / 1000;
                                가동비율_tot += 가동비율[a];
                            }
                        }

                        for (int a = 0; a < ce.Length; a++)
                        {
                            if (Num[i][0] == ce[a][3])
                            {

                                Program.DB.setValue(DB.type.ProjDB, "Cooling_ce_Form", "존번호,프로젝트유형,냉방시스템,공급설비,용량,소비전력,부하율",
                            "'" + Zone[n][0] + "','" + 프로젝트유형[0][0] +  "','"
                            + Num[i][0] + "','"
                            + ce[a][0] + "','" + 용량[a] + "','" + 소비전력[a] + "','"
                            + (가동비율[a] / 가동비율_tot) + "'", "존번호,냉방시스템,공급설비");
                            }
                        }
                    }
                }
            }
        }

        public static void Cooling_ce_zone_calc_Element(string ProjNum)
        {
            Program.DB.deleteTable(DB.type.ProjDB, "Cooling_ce_Form_Element");
            Program.DB.initTable(DB.type.ProjDB, "Cooling_ce_Form_Element");
            string[][] Zone = Program.DB.getValue(ProjNum, "ZoneGeneral_Form", "존번호,기존존", "냉난방유무 ='냉난방' OR 냉난방유무 = '냉방'");
            string[][] PostZone = Program.DB.getValue(DB.type.ProjDB, "ZoneGeneral_Form", "존번호,기존존", "");
            if (Zone.Length > 0 && PostZone.Length > 0)
            {
                double[] 가동비율_tot_Element = new double[PostZone.Length];
                for (int k = 0; k < PostZone.Length; k++)
                {
                    for (int n = 0; n < Zone.Length; n++)
                    {
                        string[][] ce = Program.DB.getValue(ProjNum, "Cooling_ce_Form", "공급설비,공급설비종류,가동시간,냉방시스템,용량,소비전력", "존번호 = '" + Zone[n][0] + "'");
                        for (int a = 0; a < ce.Length; a++)
                        {

                            ArrayList split = Split_(PostZone[k][1]);
                            for (int x = 0; x < split.Count; x++)
                            {
                                if (split[x].ToString() == Zone[n][0])
                                {

                                    string[][] value = Program.DB.querySQL(ProjNum, "select a.Qb_a, b.부하율 from Zone_52016_Result as a Inner Join Cooling_ce_Form as b on a.존번호= b.존번호 where a.난방_냉방='냉방' and 월='1월' and a.존번호='" + split[x].ToString() + "' and b.공급설비='" + ce[a][0] + "'");
                                    if (value.Length > 0)
                                    {
                                        가동비율_tot_Element[k] += Program.UTIL.ToDoubleOrZero(value[0][0]) * Program.UTIL.ToDoubleOrZero(value[0][1]);
                                    }
                                    goto goto_End;
                                }
                            }
                        goto_End: a = a;
                        }
                    }
                }
                for (int k = 0; k < PostZone.Length; k++)
                {
                    for (int n = 0; n < Zone.Length; n++)
                    {

                        string[][] ce = Program.DB.getValue(ProjNum, "Cooling_ce_Form", "공급설비,공급설비종류,가동시간,냉방시스템,용량,소비전력", "존번호 = '" + Zone[n][0] + "'");
                        double[] 가동비율 = new double[ce.Length];
                        for (int a = 0; a < ce.Length; a++)
                        {

                            ArrayList split = Split_(PostZone[k][1]);
                            for (int x = 0; x < split.Count; x++)
                            {
                                if (split[x].ToString() == Zone[n][0])
                                {

                                    string[][] value = Program.DB.querySQL(ProjNum, "select a.Qb_a, b.부하율 from Zone_52016_Result as a Inner Join Cooling_ce_Form as b on a.존번호= b.존번호 where a.난방_냉방='냉방' and 월='1월' and a.존번호='" + split[x].ToString() + "' and b.공급설비='" + ce[a][0] + "'");
                                    if (value.Length > 0)
                                    {
                                        가동비율[a] = Program.UTIL.ToDoubleOrZero(value[0][0]) * Program.UTIL.ToDoubleOrZero(value[0][1]);
                                    }
                                    goto goto_End;
                                }
                            }
                        goto_End: a = a;
                        }
                        for (int a = 0; a < ce.Length; a++)
                        {
                            if (가동비율[a] > 0 && 가동비율_tot_Element[k] > 0)
                            {
                                Program.DB.setValue(DB.type.ProjDB, "Cooling_ce_Form_Element", "존번호,냉방시스템,공급설비종류,공급설비,가동시간,용량,소비전력,부하율",
                            "'" + Zone[n][0] + "','"
                            + ce[a][3] + "','" + ce[a][1] + "','" + ce[a][0] + "','" + ce[a][2] + "','" + ce[a][4] + "','" + ce[a][5] + "','"
                            + (가동비율[a] / 가동비율_tot_Element[k]) + "'", "존번호,냉방시스템,공급설비");
                            }
                        }
                    }
                }
            }
        }


        public static void Cooling_Save(Cal_Cooling cc1)
        {
            //설비정보와 보조설비정보는 따로따로
            cc1.QCa_nd = 0;
            cc1.QCa_ce = 0;
            cc1.QCa_d = 0;
            cc1.QCa_s = 0;
            cc1.QCa_out = 0;
            cc1.QCa_f = 0;
            cc1.QCa_p = 0;

            for (int i = 0; i < 12; i++)
            {
                cc1.QCa_nd += cc1.QC_nd[i];
                cc1.QCa_ce += cc1.QC_ce[i];
                cc1.QCa_d += cc1.QC_d[i];
                cc1.QCa_s += cc1.QC_s[i];
                cc1.QCa_out += cc1.QC_out[i];
                cc1.QCa_f += cc1.QC_f[i];

            }

            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            string[] mth = new string[12];
            for (int i = 0; i < 12; i++)
            {
                mth[i] = (i+1).ToString() + "월";

                Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "프로젝트유형,프로젝트번호, 번호, 명칭, 냉방설비, 냉방출력, 냉방성능, 대기전력, 설치대수, Fuel,월,열원설비",
                "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + cc1.CoolingNum + "','" + cc1.CoolingName + "','" + cc1.CG + "','" + cc1.Power_f + "','" + cc1.EER_f + "','" + cc1.Pctrl_f + "','" + cc1.Number_f + "','" + cc1.Carrier + "','" + mth[i] + "','" + cc1.source + "'", "번호,월");
                if (double.IsNaN(cc1.QCa_nd)) { cc1.QCa_nd = 0; }
                if (double.IsNaN(cc1.QCa_ce)) { cc1.QCa_ce = 0; }
                if (double.IsNaN(cc1.QCa_d)) { cc1.QCa_d = 0; }
                if (double.IsNaN(cc1.QCa_s)) { cc1.QCa_s = 0; }
                if (double.IsNaN(cc1.QCa_out)) { cc1.QCa_out = 0; }
                if (double.IsNaN(cc1.QCa_f)) { cc1.QCa_f = 0; }
                Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,QCb_a,QCa_ce,QCa_d,QCa_s,QCa_out,QCa_f,Sto_Tank,Sto_Type",
                          "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.QCa_nd + "','" + cc1.QCa_ce + "','" + cc1.QCa_d + "','" + cc1.QCa_s + "','" + cc1.QCa_out + "','" + cc1.QCa_f + "','" + cc1.Sto_Tank + "','" + cc1.Sto_Type + "'", "번호,월");
                if (double.IsNaN(cc1.QC_f[i])) { cc1.QC_f[i] = 0; }
                if (double.IsNaN(cc1.SEER_c[i])) { cc1.SEER_c[i] = 0; }
                if (double.IsNaN(cc1.EER_c[i])) { cc1.EER_c[i] = 0; }
                if (double.IsNaN(cc1.QC_out[i])) { cc1.QC_out[i] = 0; }
                if (double.IsNaN(cc1.QC_ce[i])) { cc1.QC_ce[i] = 0; }
                if (double.IsNaN(cc1.QC_d[i])) { cc1.QC_d[i] = 0; }
                if (double.IsNaN(cc1.QC_s[i])) { cc1.QC_s[i] = 0; }
                if (double.IsNaN(cc1.QC_nd[i])) { cc1.QC_nd[i] = 0; }
                Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,QC_f, SEER_c, EER_c,QC_out,QC_ce,QC_d,QC_s,QC_nd",
                           "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.QC_f[i] + "', '" + cc1.SEER_c[i] + "','" + cc1.EER_c[i] + "','" + cc1.QC_out[i] + "','" + cc1.QC_ce[i] + "','" + cc1.QC_d[i] + "','" + cc1.QC_s[i] + "','" + cc1.QC_nd[i] + "'", "번호,월");
                if (double.IsNaN(cc1.W[i])) { cc1.W[i] = 0; }
                if (double.IsNaN(cc1.W_ce[i])) { cc1.W_ce[i] = 0; }
                if (double.IsNaN(cc1.W_d[i])) { cc1.W_d[i] = 0; }
                if (double.IsNaN(cc1.W_s[i])) { cc1.W_s[i] = 0; }
                if (double.IsNaN(cc1.W_g[i])) { cc1.W_g[i] = 0; }
                Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,W,W_g,W_ce,W_d,W_s",
                           "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.W[i] + "', '" + cc1.W_g[i] + "','" + cc1.W_ce[i] + "','" + cc1.W_d[i] + "','" + cc1.W_s[i] + "'", "번호,월");


                if (cc1.ZoneNameList.Count > 0)
                {

                    if (double.IsNaN(cc1.ZoneNumber_f)) { cc1.ZoneNumber_f = 0; }
                    if (double.IsNaN(cc1.QC_a_z)) { cc1.QC_a_z = 0; }
                    if (double.IsNaN(cc1.Qc_max_z)) { cc1.Qc_max_z = 0; }
                    if (double.IsNaN(cc1.A_z)) { cc1.A_z = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,개수_z,QCb_a_z,QC_Max_z,공급설비1_z,공급설비2_z,A_z",
                           "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.ZoneNumber_f + "','" + cc1.QC_a_z + "','" + cc1.Qc_max_z + "','" + cc1.ceType1 + "','" + cc1.ceType2 + "','" + cc1.A_z + "'", "번호,월");

                    if (double.IsNaN(cc1.QC_out_z[i])) { cc1.QC_out_z[i] = 0; }
                    if (double.IsNaN(cc1.QC_ce_z[i])) { cc1.QC_ce_z[i] = 0; }
                    if (double.IsNaN(cc1.QC_d_z[i])) { cc1.QC_d_z[i] = 0; }
                    if (double.IsNaN(cc1.QC_s_z[i])) { cc1.QC_s_z[i] = 0; }
                    if (double.IsNaN(cc1.QC_nd_z[i])) { cc1.QC_nd_z[i] = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,QC_out_z, QC_ce_z, QC_d_z, QC_s_z, QC_nd_z",
                               "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.QC_out_z[i] + "','" + cc1.QC_ce_z[i] + "','" + cc1.QC_d_z[i] + "','" + cc1.QC_s_z[i] + "','" + cc1.QC_nd_z[i] + "'", "번호,월");

                }
                if (cc1.AhuNameList.Count > 0)
                {
                    if (double.IsNaN(cc1.AhuNumber_f)) { cc1.AhuNumber_f = 0; }
                    if (double.IsNaN(cc1.QC_a_ahu)) { cc1.QC_a_ahu = 0; }
                    if (double.IsNaN(cc1.Qc_max_ahu)) { cc1.Qc_max_ahu = 0; }
                    if (double.IsNaN(cc1.A_ahu)) { cc1.A_ahu = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,개수_ahu,QCb_a_ahu,QC_Max_ahu,공급설비1_ahu,공급설비2_ahu,A_ahu",
                           "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.AhuNumber_f + "','" + cc1.QC_a_ahu + "','" + cc1.Qc_max_ahu + "','" + cc1.ceType1 + "','" + cc1.ceType2 + "','" + cc1.A_ahu + "'", "번호,월");

                    if (double.IsNaN(cc1.QC_out_ahu[i])) { cc1.QC_out_ahu[i] = 0; }
                    if (double.IsNaN(cc1.QC_ce_ahu[i])) { cc1.QC_ce_ahu[i] = 0; }
                    if (double.IsNaN(cc1.QC_d_ahu[i])) { cc1.QC_d_ahu[i] = 0; }
                    if (double.IsNaN(cc1.QC_s_ahu[i])) { cc1.QC_s_ahu[i] = 0; }
                    if (double.IsNaN(cc1.QC_nd_ahu[i])) { cc1.QC_nd_ahu[i] = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,QC_out_ahu, QC_ce_ahu, QC_d_ahu, QC_s_ahu, QC_nd_ahu",
                              "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.QC_out_ahu[i] + "','" + cc1.QC_ce_ahu[i] + "','" + cc1.QC_d_ahu[i] + "','" + cc1.QC_s_ahu[i] + "','" + cc1.QC_nd_ahu[i] + "'", "번호,월");

                }
                if (cc1.CG != "실외기")
                {

                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,압축기종류",
                                               "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.Comp_f + "','" + cc1.CWout + "'", "번호,월");
                }
                if (cc1.펌프유무 == "펌프 있음") //펌프유무
                {
                    if (double.IsNaN(cc1.CSWin)) { cc1.CSWin = 0; }
                    if (double.IsNaN(cc1.CSWout)) { cc1.CSWout = 0; }
                    if (double.IsNaN(cc1.P1power)) { cc1.P1power = 0; }
                    if (double.IsNaN(cc1.P2power)) { cc1.P2power = 0; }
                    if (double.IsNaN(cc1.SP1power)) { cc1.SP1power = 0; }
                    if (double.IsNaN(cc1.SP2power)) { cc1.SP2power = 0; }
                    if (double.IsNaN(cc1.CWout)) { cc1.CWout = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,CSWin,CSWout,P1power,P2power,Pump1Valve,SP1power,SP2power,SPValve,냉수출구온도",
                                               "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.CSWin + "','" + cc1.CSWout + "','" + cc1.P1power + "','" + cc1.P2power + "','" + cc1.PumpControl + "','" + cc1.SP1power + "','" + cc1.SP2power + "','" + cc1.SPumpControl + "','" + cc1.CWout + "'", "번호,월");
                }
                if (cc1.CG == "수냉식냉동기" || cc1.CG == "흡수식냉동기")
                {
                    if (double.IsNaN(cc1.CTPower_f)) { cc1.CTPower_f = 0; }
                    Program.DB.setValue(DB.type.ProjDB, "CoolingSystem_Result", "번호,월,CTPower",
                                               "'" + cc1.CoolingNum + "','" + mth[i] + "','" + cc1.CTPower_f + "'", "번호,월");
                }
            }
        }
        #endregion

        #region 급탕
        public static void DHW_LoadData(DHW DHW1, string ProjNum)
        {
            DHW1.Load_Zonedata(ProjNum);
            DHW1.Load_DHWGeneral(ProjNum);
            DHW1.Load_DistributionData(ProjNum);
            DHW1.Load_Boiler_general(ProjNum);
            DHW1.Load_Solar_general(ProjNum);
            DHW1.Load_FC_general(ProjNum);
            DHW1.Load_HP_general(ProjNum);
            DHW1.Load_DH_general(ProjNum);
            DHW1.Load_PumpData(ProjNum);
            DHW1.Load_StorageData(ProjNum);
        }
        public static void DHW_Calc(DHW DHW1, string ProjNum)
        {
            // 부하 준비와 신재생 적용 후 남은 급탕 부하를 계산한다.
            DHW1.LoadCalc_Boiler(ProjNum);
            DHW1.LoadCalc_HP(ProjNum);
            DHW1.LoadCalc_DH(ProjNum);
            DHW1.nan();
        }
        private static void DHW_Save(DHW DHW1)
        {
            
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            int i = -1;
            String MTH;
            
            for (int mth = 0; mth <= 11; mth++)
            {

                MTH = (mth + 1).ToString() + "월";
                Program.DB.setValue(DB.type.ProjDB, "DHWSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                         "월," +
                         "Qwb_mth_sum,theta_ih_avg,Qw_a_sum,th_op_day_avg,theta_i_h_set_avg,dop_mth_avg," +
                         "Qw_d,Qw_s,Qw_gen,Qw_outg,Qw_f," +
                         "Ww_d,Ww_s,Ww_g," +
                         "Qw_gen_day,Qw_gen_p0_day,eta_pn_w,연료",
                         "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + DHW1.DHWNum + "','" + MTH + "','" +
                         DHW1.Qwb_mth_sum[mth] + "','" + DHW1.theta_ih_avg[mth] + "','" + DHW1.Qw_a_sum + "','" + DHW1.th_op_day_avg + "','" + DHW1.theta_i_h_set_avg + "','" + DHW1.dop_mth_avg[mth] + "','" +
                         DHW1.Qw_d[mth] + "','" + DHW1.Qw_s[mth] + "','" + DHW1.Qw_gen[mth] + "','" + DHW1.Qw_outg[mth] + "','" + DHW1.Qw_f[mth] + "','" +
                         DHW1.Ww_d[mth] + "','" + DHW1.Ww_s[mth] + "','" + DHW1.Ww_g[mth] + "','" +
                         DHW1.Qw_gen_day[mth] + "','" + DHW1.Qw_gen_p0_day[mth] + "','" + DHW1.eta_pn_w[mth] + "','" + DHW1.Carrier
                          + "'", "번호,월"); ;

                Program.DB.setValue(DB.type.ProjDB, "DHWSystem_Result", "프로젝트번호,프로젝트유형,번호," +
                        "월," +
                        "Qw_sol",
                        "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + DHW1.DHWNum + "','" + MTH + "','" +
                        DHW1.Qw_sol[mth]
                         + "'", "번호,월"); ;
            }
            Program.DB.saveProject();
        }
        #endregion

        #region 파이널       
        public static void Final_Calc(Final final1, string ProjNum, Boolean check) //신재생 제외 에너지소요량 
        {

            final1.Calc_Qtot(ProjNum);
            if (check)
            { final1.reg_분배(ProjNum); }
            else { }
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            if (프로젝트유형[0][0] =="1" || 프로젝트유형[0][0] == "4")
            {
                final1.Calc_Qbase_elec(ProjNum);
                final1.Calc_Qbase_gas(ProjNum);
            }
            else
            {
                string[][] res = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "기존프로젝트");
                if (res.Length > 0 && res[0][0] != "")
                {
                    for(int mth = 0; mth < 12; mth++)
                    {
                        string[][] Final2 = Program.DB.querySQL(res[0][0], "SELECT 기저에너지 FROM FinalEnergy_Result where 연료 = '전기' and 월 = '" + (mth + 1).ToString() + "월'");
                        if (Final2.Length > 0)
                        {
                            final1.Qbase_elec[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][0]);
                        }

                       Final2 = Program.DB.querySQL(res[0][0], "SELECT 기저에너지 FROM FinalEnergy_Result where not 연료 = '전기' and not 연료 ='전체' and 월 = '" + (mth + 1).ToString() + "월'");
                        if (Final2.Length > 0)
                        {
                            final1.Qbase_gas[mth] = Program.UTIL.ToDoubleOrZero(Final2[0][0]);
                        }
                    }                    
                }
            }

            if (check)
            {
                final1.reg_빼기(ProjNum);
            }
            for (int mth = 0; mth < 12; mth++)
            {
                final1.Qf_elec_tot_mth[mth] = Math.Max(0, final1.Qhf_elec[mth] + final1.Qcf_elec[mth] + final1.Qwf_elec[mth] + final1.Qlf_elec[mth] + final1.Qvf_elec[mth] + final1.Qbase_elec[mth]);
                final1.Qf_gas_tot_mth[mth] = final1.Qhf_gas[mth] + final1.Qcf_gas[mth] + final1.Qwf_gas[mth] + final1.Qlf_gas[mth] + final1.Qvf_gas[mth] + final1.Qbase_gas[mth];
            }
            if (!check) { Finals[ProjNum] = final1; } // 태양광 계산에는 차감 전 결과를 전달
        }

        private static void Final_Save(Final final1)
        {
            #region 전기
            String MTH;
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            string[][] PNum = Program.DB.querySQL(DB.type.ProjListDB, "Select pnum from projects where current = '1'");
            for (int mth = 0; mth <= 11; mth++)
            {
                MTH = (mth + 1).ToString() + "월";
                Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," +
                    "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량,난방_차감전,냉방_차감전,급탕_차감전,조명_차감전,공조_차감전",
                    "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + MTH + "','" + "전기" + "','" +
                    final1.Qhf_elec[mth] + "','" + final1.Qcf_elec[mth] + "','" + final1.Qwf_elec[mth] + "','" + final1.Qlf_elec[mth] + "','" +
                    final1.Qvf_elec[mth] + "','" + final1.Qbase_elec[mth] + "','" + final1.Qreg_elec_tot[mth] + "','" + Math.Max( final1.Qf_elec_tot_mth[mth],0) + "','" + final1.Qhf_elec_차감전[mth] + "','" + final1.Qcf_elec_차감전[mth] + "','" + final1.Qwf_elec_차감전[mth] + "','" + final1.Qlf_elec_차감전[mth] + "','" + final1.Qvf_elec_차감전[mth]
                    + "'", "번호,월,연료"); 

            }

            double Qhf_elec_a = 0, Qcf_elec_a = 0, Qwf_elec_a = 0, Qlf_elec_a = 0, Qvf_elec_a = 0, Qbase_elec_a = 0, Qreg_elec_a =0, Qf_elec_tot_a = 0;
            double Qhf_elec_차감전_a = 0, Qcf_elec_차감전_a = 0, Qwf_elec_차감전_a = 0, Qlf_elec_차감전_a = 0, Qvf_elec_차감전_a = 0;

            for (int mth = 0; mth < 12; mth++)
            {
                Qhf_elec_a += final1.Qhf_elec[mth];
                Qcf_elec_a += final1.Qcf_elec[mth];
                Qwf_elec_a += final1.Qwf_elec[mth];
                Qlf_elec_a += final1.Qlf_elec[mth];
                Qvf_elec_a += final1.Qvf_elec[mth];
                Qreg_elec_a += final1.Qreg_elec_tot[mth];
                Qf_elec_tot_a += Math.Max(0, final1.Qf_elec_tot_mth[mth]);
                Qbase_elec_a += final1.Qbase_elec[mth];
                Qhf_elec_차감전_a += final1.Qhf_elec_차감전[mth];
                Qcf_elec_차감전_a += final1.Qcf_elec_차감전[mth];
                Qwf_elec_차감전_a += final1.Qwf_elec_차감전[mth];
                Qlf_elec_차감전_a += final1.Qlf_elec_차감전[mth];
                Qvf_elec_차감전_a += final1.Qvf_elec_차감전[mth];
            }
            Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," +
                     "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량,난방_차감전,냉방_차감전,급탕_차감전,조명_차감전,공조_차감전",
                     "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + "연간" + "','" + "전기" + "','" +
                     Qhf_elec_a + "','" + Qcf_elec_a + "','" + Qwf_elec_a + "','" + Qlf_elec_a + "','" +
                     Qvf_elec_a + "','" + Qbase_elec_a + "','" + Qreg_elec_a + "','" + Qf_elec_tot_a + "','" + Qhf_elec_차감전_a + "','" + Qcf_elec_차감전_a + "','" + Qwf_elec_차감전_a + "','" + Qlf_elec_차감전_a + "','" + Qvf_elec_차감전_a
                     + "'", "번호,월,연료");
            #endregion
            #region 가스
            string Carrier = "";
            if (final1.Carrier_h != "" && final1.Carrier_h != null) { Carrier = final1.Carrier_h; } else if (final1.Carrier_w != "" && final1.Carrier_w != null) { Carrier = final1.Carrier_w; } else if (final1.Carrier_c != "" && final1.Carrier_c != null) { Carrier = final1.Carrier_c; }
            if (Carrier == "LNG" || Carrier == "LPG") { Carrier = "가스"; }
            if (Carrier == "")
            {
                for (int reIndex = 0; reIndex < CALC.RESystemKeys.Count; reIndex++)
                {
                    RESystem system = Program.CALC.getRESystem(CALC.RESystemKeys[reIndex]);
                    if (system.RE_Production_Consumption == "소비" && system.RE_Consumption_Carrier == "가스")
                    {
                        Carrier = "가스";
                        break;
                    }
                }
            }
            if (Carrier != "")
            {
                for (int mth = 0; mth <= 11; mth++)
                {
                    MTH = (mth + 1).ToString() + "월";
                    Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," +
                        "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량",
                        "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + MTH + "','" + Carrier + "','" +
                        final1.Qhf_gas[mth] + "','" + final1.Qcf_gas[mth] + "','" + final1.Qwf_gas[mth] + "','" + final1.Qlf_gas[mth] + "','" +
                        final1.Qvf_gas[mth] + "','" + final1.Qbase_gas[mth] + "','" + "0" + "','" + final1.Qf_gas_tot_mth[mth]
                        + "'", "번호,월,연료"); 
                }
            }
            double Qhf_gas_a = 0, Qcf_gas_a = 0, Qwf_gas_a = 0, Qlf_gas_a = 0, Qvf_gas_a = 0, Qbase_gas_a = 0, Qf_gas_tot_a = 0;

            for (int mth = 0; mth < 12; mth++)
            {
                Qhf_gas_a += final1.Qhf_gas[mth];
                Qcf_gas_a += final1.Qcf_gas[mth];
                Qwf_gas_a += final1.Qwf_gas[mth];
                Qlf_gas_a += final1.Qlf_gas[mth];
                Qvf_gas_a += final1.Qvf_gas[mth];
                Qbase_gas_a += final1.Qbase_gas[mth];
                Qf_gas_tot_a += final1.Qf_gas_tot_mth[mth];
            }
            Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," +
                     "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량",
                     "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + "연간" + "','" + Carrier + "','" +
                     Qhf_gas_a + "','" + Qcf_gas_a + "','" + Qwf_gas_a + "','" + Qlf_gas_a + "','" +
                     Qvf_gas_a + "','" + Qbase_gas_a + "','" + "0" + "','" + Qf_gas_tot_a
                     + "'", "번호,월,연료");
            #endregion

            #region 전체
            for (int mth = 0; mth <= 11; mth++)
            {
                MTH = (mth + 1).ToString() + "월";
                Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," + "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + MTH + "','" + "전체" + "','" + (final1.Qhf_elec[mth]+ final1.Qhf_gas[mth]) + "','" + (final1.Qcf_elec[mth]+final1.Qcf_gas[mth]) + "','" + (final1.Qwf_elec[mth]+final1.Qwf_gas[mth]) + "','" + (final1.Qlf_elec[mth] + final1.Qlf_gas[mth]) + "','" + (final1.Qvf_elec[mth] + final1.Qvf_gas[mth]) + "','" + (final1.Qbase_elec[mth]+final1.Qbase_gas[mth]) + "','" + final1.Qreg_elec_tot[mth]  + "','" + Math.Max((final1.Qf_elec_tot_mth[mth]+final1.Qf_gas_tot_mth[mth]),0) + "'", "번호,월,연료");
            }

            Program.DB.setValue(DB.type.ProjDB, "FinalEnergy_Result", "프로젝트번호,프로젝트유형,번호,월,연료," + "난방,냉방,급탕,조명,공조,기저에너지,신재생에너지,총에너지소요량", "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + PNum[0][0] + "','" + "연간" + "','" + "전체" + "','" + (Qhf_elec_a+Qhf_gas_a) + "','" + (Qcf_elec_a + Qcf_gas_a) + "','" + (Qwf_elec_a + Qwf_gas_a) + "','" + (Qlf_elec_a + Qlf_gas_a) + "','" + (Qvf_elec_a + Qvf_gas_a) + "','" + (Qbase_elec_a + Qbase_gas_a) + "','" + Qreg_elec_a + "','" + Math.Max((Qf_elec_tot_a + Qf_gas_tot_a),0) + "'", "번호,월,연료");
            #endregion

        }
        #endregion

        #region 신재생
        public static bool RESystemCalc(string ProjNum)
        {
            PVCalc(ProjNum);
            PV_Save_Memory(ProjNum);
            WPCalc(ProjNum);
            WP_Save_Memory(ProjNum);
            return true;
        }
        public static bool PVCalc(string ProjNum)
        {
            PVs.Clear();
            string[][] PVNum = Program.DB.getValue(ProjNum, "PV_Form", "번호");
            for (int i = 0; i < PVNum.Length; i++)
            {
                Cal_RESystem PV = new Cal_RESystem(PVNum[i][0]);
                PVs[PVNum[i][0]] = PV;
                PV.PVcalReady(ProjNum);
                if (PV.PVdata[6] == "독립형")
                {
                    if (!Finals.ContainsKey(ProjNum)) { throw new InvalidOperationException("독립형 태양광 계산 전에 건물 전기소요량을 계산해야 합니다."); }
                    for (int mth = 0; mth < 12; mth++)
                    {
                        PV.Qf_elec[mth] = Math.Max(0, Finals[ProjNum].Qf_elec_tot1[mth] + Finals[ProjNum].Qbase_elec[mth]);
                    }
                }
                PV.PVcal();
            }
            return true;
        }
        public static void PV_Save_Memory(string ProjNum)
        {
            string[][] PVNum = Program.DB.getValue(ProjNum, "PV_Form", "번호");
            for (int i = 0; i < PVNum.Length; i++) { PVs[PVNum[i][0]].Save_Memory_PV(); }
        }
        public static void PV_Save(string ProjNum)
        {
            string[][] PVNum = Program.DB.getValue(ProjNum, "PV_Form", "번호");
            for (int i = 0; i < PVNum.Length; i++) { PVs[PVNum[i][0]].PVsave(ProjNum); }
        }
        public static bool WPCalc(string ProjNum)
        {
            WPs.Clear();
            string[][] WPNum = Program.DB.getValue(ProjNum, "WindPower_Form", "번호");
            for (int i = 0; i < WPNum.Length; i++)
            {
                Cal_RESystem WP = new Cal_RESystem(WPNum[i][0]);
                WPs[WPNum[i][0]] = WP;
                WP.WP_LoadData(ProjNum);
                WP.WP_Calc_V1();
                WP.WP_Calc_V2();
                WP.WP_Calc_t_wkn();
                WP.WP_Calc_Qfwps();
            }
            return true;
        }
        public static void WP_Save_Memory(string ProjNum)
        {
            string[][] WPNum = Program.DB.getValue(ProjNum, "WindPower_Form", "번호");
            for (int i = 0; i < WPNum.Length; i++) { Save_Memory_WP(WPNum[i][0], WPs[WPNum[i][0]].Qfwps); }
        }
        public static void WP_Save(string ProjNum)
        {
            string[][] 프로젝트유형 = Program.DB.getValue(ProjNum, "BuildingGeneral", "프로젝트유형번호,프로젝트번호");
            string[][] WPNum = Program.DB.getValue(ProjNum, "WindPower_Form", "번호");
            for (int i = 0; i < WPNum.Length; i++)
            {
                for (int mth = 0; mth < 12; mth++)
                {
                    Program.DB.setValue(DB.type.ProjDB, "WindPower_Result", "프로젝트번호,프로젝트유형,번호,월,Qfwps", "'" + 프로젝트유형[0][1] + "','" + 프로젝트유형[0][0] + "','" + WPNum[i][0] + "','" + (mth + 1) + "월','" + WPs[WPNum[i][0]].Qfwps[mth] + "'", "번호,월");
                }
            }
            Program.DB.saveProject();
        }
        public static void Save_Memory_WP(string WPNum, double[] WP_Q)
        {
            string RESystemNum = null;

            if (CALC.RESystems.Count == 0)
            {
                RESystemNum = "RE01";
            }


            ArrayList arr_renum = new ArrayList();
            int i = 0;
            for (int reIndex = 0; reIndex < CALC.RESystemKeys.Count; reIndex++)
            {
                RESystem system = Program.CALC.getRESystem(CALC.RESystemKeys[reIndex]);
                if (!arr_renum.Contains(system.RE_Num))
                {
                    arr_renum.Add(system.RE_Num);
                    i++;
                }
            }

            RESystemNum = "RE0" + (i + 1);

            for (int reIndex = 0; reIndex < CALC.RESystemKeys.Count; reIndex++)
            {
                RESystem system = Program.CALC.getRESystem(CALC.RESystemKeys[reIndex]);
                if (system != null && system.RESystem_Num() == WPNum)
                {
                    RESystemNum = system.Num();
                    break; // 찾았으면 더 이상 반복하지 않음
                }
            }

            RESystem news = new RESystem(RESystemNum, "생산", "전기", "");
            news.RE_Production_Consumption = "생산";
            news.RE_Production_Type = "전기";
            news.RE_RESystem_Num = WPNum;
            news.RE_RESystem_Type = "풍력시스템";
            news.RE_TotalE = WP_Q;
            CALC.Register_RESystem(news);
        }
        public static void Save_RESystem(string ProjNum)
        {

            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호");
            for (int reIndex = 0; reIndex < CALC.RESystemKeys.Count; reIndex++)
            {
                RESystem s = Program.CALC.getRESystem(CALC.RESystemKeys[reIndex]);
                double[] tot, h, c, w, l, v = new double[12];
                tot = s.TotalE();
                h = s.HeatingE();
                c = s.CoolingE();
                w = s.DHWE();
                l = s.LightingE();
                v = s.AHUE();

                for (int mth = 0; mth < 12; mth++)
                {
                    Program.DB.setValue(DB.type.ProjDB, "RESystem_Result", "프로젝트번호,프로젝트유형,번호,신재생시스템,신재생시스템유형,생산소비,생산유형,소비연료,월,난방설비,냉방설비,급탕설비,총에너지,난방,냉방,급탕,조명,공조",
                "'" + ProjNum + "','" + 프로젝트유형[0][0] + "','" + s.Num() + "','" + s.RESystem_Num() + "','" + s.RESystem_Type() + "','" +
                s.Production_Consumption() + "','" + s.Production_Type() + "','" + s.Consumption_Carrier() + "','" +
                (mth + 1) + "월" + "','" + s.Heating_Num() + "','" + s.Cooling_Num() + "','" + s.DHW_Num() + "','" +
               tot[mth].ToString() + "','" + h[mth].ToString() + "','" + c[mth].ToString() + "','" + w[mth].ToString() + "','" + l[mth].ToString() + "','" + v[mth].ToString()
                + "'", "번호,신재생시스템,신재생시스템유형,생산소비,생산유형,소비연료,월,난방설비,냉방설비,급탕설비");
                }
            }
               
        }
        #endregion



        public static bool AltCalc()
        {
            ElementCalc();
            RuleCalc();
            return true;
        }
        public static bool ElementCalc()
        {
            Cal_Alt cal = new Cal_Alt();
            Program.DB.deleteTable(DB.type.ProjDB, "FinalEnergy_Result_Element");
            Program.DB.initTable(DB.type.ProjDB, "FinalEnergy_Result_Element");
            Program.DB.deleteTable(DB.type.ProjDB, "Zone_Alt_Result");
            Program.DB.initTable(DB.type.ProjDB, "Zone_Alt_Result");

            Program.DB.deleteTable(DB.type.ProjDB, "Heating_ce_Form_Element");
            Program.DB.initTable(DB.type.ProjDB, "Heating_ce_Form_Element");
            Program.DB.deleteTable(DB.type.ProjDB, "Heating_Result_Element");
            Program.DB.initTable(DB.type.ProjDB, "Heating_Result_Element");

            Program.DB.deleteTable(DB.type.ProjDB, "Cooling_ce_Form_Element");
            Program.DB.initTable(DB.type.ProjDB, "Cooling_ce_Form_Element");
            Program.DB.deleteTable(DB.type.ProjDB, "Cooling_Result_Element");
            Program.DB.initTable(DB.type.ProjDB, "Cooling_Result_Element");
            Program.DB.deleteTable(DB.type.ProjDB, "DHWSystem_Result_Element");
            Program.DB.initTable(DB.type.ProjDB, "DHWSystem_Result_Element");
            string[][] Type = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호", "");
            if (Type.Length > 0)
            {
                if (Type[0][0] != "1" && Type[0][0] != "4")
                {
                    for (int i = 0; i < ElementAlt.Length; i++)
                    {
                        cal.Calc_Element(ElementAlt[i]);
                    }
                }
            }
            return true;
        }
        public static bool RuleCalc()
        {
            Cal_Rule cal = new Cal_Rule();
            Program.DB.deleteTable(DB.type.ProjDB, "FinalEnergy_Result_Rule");
            Program.DB.initTable(DB.type.ProjDB, "FinalEnergy_Result_Rule");
            for (int i = 0; i < RuleAlt.Length; i++)
            {
                Clear_RESystems();
                cal.Calc_Rule(RuleAlt[i]);
            }
            return true;
        }
        /////////////////////////////////////////////////////////////////////////////////////

        public static Dictionary<string, Delegate> _calculations = new Dictionary<string, Delegate>();
        public static Dictionary<string, Zone> Zones = new Dictionary<string, Zone>();
        public static Dictionary<string, ZoneDHU> ZoneDHUs = new Dictionary<string, ZoneDHU>();
        public static Dictionary<string, ZoneLight> ZoneLights = new Dictionary<string, ZoneLight>();
        public static Dictionary<string, Heating> Heatings = new Dictionary<string, Heating>();
        public static Dictionary<string, Cal_Cooling> Coolings = new Dictionary<string,Cal_Cooling >();
        public static Dictionary<string, AHU> AHUs = new Dictionary<string, AHU>();
        public static Dictionary<string, DHW> DHWs = new Dictionary<string, DHW>();
        public static Dictionary<string, Cal_RESystem> PVs = new Dictionary<string, Cal_RESystem>();
        public static Dictionary<string, Cal_RESystem> WPs = new Dictionary<string, Cal_RESystem>();
        public static Dictionary<string, Final> Finals = new Dictionary<string, Final>();
        public static Dictionary<string, RESystem> RESystems = new Dictionary<string, RESystem>();
        public static List<string> RESystemKeys = new List<string>();
        public static string[] ElementAlt = { "조닝", "외벽", "지붕", "최하층바닥", "창호", "커튼월창", "외부출입문", "기밀+열회수기", "난방", "냉방", "급탕", "조명", "공조", "태양광","풍력", "기밀" }; //기밀은 요소기술별 합계 계산 시 제외되어야 하므로 마지막 순서여야 함 
      //  public static string[] RuleAlt = { "기밀", "기밀+열회수기" };
        public static string[] RuleAlt = { "외벽", "지붕", "최하층바닥", "창호", "커튼월창", "외부출입문", "기밀", "기밀+열회수기", "조명", "보일러", "냉난방EHP", "냉방EHP", "공냉식냉동기", "수냉식냉동기", "냉난방GHP", "흡수식냉온수기", "태양광" };
        public Zone getZone(string zoneNum)
        {
            if (Zones.ContainsKey(zoneNum))
            {
                return Zones[zoneNum];
            }
            else return null;
        }

        public ZoneDHU getZoneDHU(string zoneNum)
        {
            if (ZoneDHUs.ContainsKey(zoneNum))
            {
                return ZoneDHUs[zoneNum];
            }
            else return null;
        }
        public ZoneLight getZoneLight(string zoneNum)
        {
            if (ZoneLights.ContainsKey(zoneNum))
            {
                return ZoneLights[zoneNum];
            }
            else return null;
        }
        public Heating getHeating(string HeatingNum)
        {
            if (Heatings.ContainsKey(HeatingNum))
            {
                return Heatings[HeatingNum];
            }
            else return null;
        }
        public Cal_Cooling getCooling(string CoolingNum)
        {
            if (Coolings.ContainsKey(CoolingNum))
            {
                return Coolings[CoolingNum];
            }
            else return null;
        }
        public AHU getAHU(string AHUNum)
        {
            if (AHUs.ContainsKey(AHUNum))
            {
                return AHUs[AHUNum];
            }
            else return null;
        }
        public DHW getDHW(string DHWNum)
        {
            if (DHWs.ContainsKey(DHWNum))
            {
                return DHWs[DHWNum];
            }
            else return null;
        }
        public Final getFinal(string Num)
        {
            if (Finals.ContainsKey(Num))
            {
                return Finals[Num];
            }
            else return null;
        }
        public static void Register_RESystem(RESystem system)
        {
            string key = system.RESystem_Type() + "+" + system.RESystem_Num() + "+" + system.Heating_Num() + "+" + system.Cooling_Num() + "+" + system.DHW_Num() + "+" + system.Production_Consumption() + "+" + system.Production_Type() + "+" + system.Consumption_Carrier();
            if (!RESystems.ContainsKey(key))
            {
                RESystemKeys.Add(key);
            }
            RESystems[key] = system;
        }

        public static void Clear_RESystems()
        {
            RESystems.Clear();
            RESystemKeys.Clear();
        }

        public RESystem getRESystem(string key)
        {
            if (RESystems.ContainsKey(key))
            {
                return RESystems[key];
            }
            else return null;
        }

        public static bool run(string[] calculations)
        {
            // 계산 직전: 밀려있던 사용자 입력 변경을 먼저 디스크에 저장한다.
            Program.DB.saveProject();

            Run_Climate();

            for (int i = 0; i < calculations.Length; i++)
            {
                _calculations[calculations[i]].DynamicInvoke();
            }

            Program.DB.saveProject();

            return true;
        }
    }
}
