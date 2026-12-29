using Microsoft.Web.WebView2.Core;
using static main.MainContents;

namespace main.subcontents
{
    public partial class ReportPrint : Form
    {
        private readonly CheckBox Check_checkBox = new CheckBox();
        private bool before;
        private CancellationTokenSource previewRequest;

        public ReportPrint()
        {
            InitializeComponent(); this.Font = new Font(UTIL.Families[0], 9.75F, FontStyle.Regular);
            Icon_pictureBox.Load(Program.gPath + "images/1sticon/7.Result_on2.png");
            Icon_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            load_table_DB();
        }

        void load_table_DB()
        {
            DataGridView grid = ReportPrint_dataGridView;
            new StackedHeaderDecorator(ReportPrint_dataGridView, DataGridViewAutoSizeColumnsMode.Fill, datagridviewDesign);
            grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "check", HeaderText = "", FillWeight = 12 });
            grid.Columns.Add("A1", "구분");
            grid.Columns.Add("A2", "레포트");
            grid.Columns.Add("A3", "상태");
            grid.Columns[1].FillWeight = 22;
            grid.Columns[2].FillWeight = 42;
            grid.Columns[3].FillWeight = 24;
            for (int i = 1; i < grid.Columns.Count; i++)
            {
                grid.Columns[i].ReadOnly = true;
                grid.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            Check_checkBox.Name = "Check_checkBox";
            Check_checkBox.AccessibleName = "인쇄 가능한 레포트 전체 선택 또는 해제";
            Check_checkBox.AutoSize = true;
            Check_checkBox.AutoCheck = false;
            Check_checkBox.BackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            Check_checkBox.Click += Check_checkBox_Click;
            grid.Controls.Add(Check_checkBox);
            // 공통 헤더가 높이를 결정한 뒤 첫 번째 열 머리글에 맞춘다.
            grid.Paint += ReportPrint_dataGridView_Paint;

            string[][] type = Program.DB.querySQL(DB.type.ProjListDB, "Select type from projects where current = '1'");
            if (type.Length == 0) { throw new InvalidOperationException("인쇄할 프로젝트를 열어 주세요."); }
            before = type[0][0] == "1" || type[0][0] == "4";
            string result = "SELECT 연료 FROM FinalEnergy_Result WHERE 월='연간' AND 총에너지소요량 IS NOT NULL AND 총에너지소요량<>'' AND ";
            bool building = HasData(result + "연료='전체'");
            AddReport(FormID.PrintReport_Main, "건물", "건물 에너지성능", building);
            AddReport(FormID.Report_Elec, "건물", "전기소요량", HasData(result + "연료='전기'"));
            string[][] fuel = Program.DB.querySQL(DB.type.ProjDB, result + "연료 NOT IN ('전체','전기')");
            AddReport(FormID.Report_Gas, "건물", fuel.Length > 0 ? fuel[0][0] + "소요량" : "기타 연료 소요량", fuel.Length > 0);

            AddAlgorithm(FormID.PrintReport_HCneed, "에너지요구량", "ZoneGeneral_Form", "Zone_52016_Result", "존번호", "Qb_mth");
            AddAlgorithm(FormID.Algorithm_Heating, "난방 에너지소요량", "HeatingSystem_Form", "HeatingSystem_Result", "번호", "Qhb_mth_sum");
            AddAlgorithm(FormID.Algorithm_Cooling, "냉방 에너지소요량", "CoolingSystem_Form", "CoolingSystem_Result", "번호", "QC_nd");
            AddAlgorithm(FormID.Algorithm_DHSystem, "급탕 에너지소요량", "DHWSystem_Form", "DHWSystem_Result", "번호", "Qwb_mth_sum");
            AddAlgorithm(FormID.Algorithm_Lighting, "조명 에너지소요량", "ZoneLighting_Form", "Zone_LightResult", "번호", "Final_kWh");
            AddAlgorithm(FormID.Algorithm_AHUSystem, "공조 에너지소요량", "AHUSystem_Form", "AHUSystem_Result", "번호", "공조소요량");

            bool opaque = HasData("SELECT 1 FROM ZoneEnvelope_3D WHERE 외피유형 IN ('외벽','지붕','최하층바닥')");
            bool window = HasData("SELECT 1 FROM ZoneEnvelope_3D WHERE 외피유형 IN ('창호','커튼월창','커튼월','외부출입문')");
            bool lighting = HasData("SELECT 1 FROM ZoneGeneral_Form");
            string hp = "SELECT 1 FROM User_AirHP WHERE 난방냉방='냉난방' AND 번호 IN (SELECT 외기히트펌프번호 FROM HeatingSystem_Form) AND ";
            bool elec = HasData(hp + "연료='전기'") || HasData("SELECT 1 FROM User_AirHP WHERE 난방냉방='냉방' AND 연료='전기' AND 번호 IN (SELECT 냉방유닛 FROM CoolingSystem_Form)");
            bool gas = HasData(hp + "연료<>'전기'") || HasData("SELECT 1 FROM User_ABS WHERE 번호 IN (SELECT 흡수식온수기번호 FROM HeatingSystem_Form)");
            bool boiler = HasData("SELECT 1 FROM User_Boiler WHERE 번호 IN (SELECT 보일러종류 FROM HeatingSystem_Form UNION SELECT 보일러종류 FROM DHWSystem_Form)") || HasData("SELECT 1 FROM User_Solar WHERE 번호 IN (SELECT 태양열번호 FROM DHWSystem_Form UNION SELECT 태양열번호 FROM HeatingSystem_Form)") || HasData("SELECT 1 FROM User_DHWHP WHERE 번호 IN (SELECT 히트펌프번호 FROM DHWSystem_Form)");
            bool chiller = HasData("SELECT 1 FROM CoolingSystem_Form WHERE 냉방유닛 IN (SELECT 번호 FROM User_AirCooler UNION SELECT 번호 FROM User_WaterCooler)");
            AddElement(FormID.Element_Structure, "불투명구조체", opaque, "'외벽','지붕','최하층바닥'", "'외벽','지붕','최하층바닥'");
            AddElement(FormID.Element_Win, "투명구조체", window, "'창호','커튼월창','외부출입문'", "'창호','커튼월창','외부출입문'");
            AddElement(FormID.Element_Lighting, "조명_기밀_환기", lighting, "'조명','기밀','기밀+열회수기','조닝'", "'조명','기밀','기밀+열회수기','조닝'");
            AddElement(FormID.Element_ElecHP, "전기HP", elec, "'냉난방EHP','냉방EHP'", "'난방','냉방'");
            AddElement(FormID.Element_GasHP, "가스HP", gas, "'냉난방GHP','흡수식냉온수기'", "'난방','냉방'");
            AddElement(FormID.Element_Boiler, "보일러_태양열", boiler, "'보일러','태양열','급탕HP'", "'난방','급탕'");
            AddElement(FormID.Element_Chielr, "냉동기", chiller, "'공냉식냉동기','수냉식냉동기'", "'냉방'");
            if (!before) { AddReport(FormID.Element_RESystem, "요소기술", "신재생시스템", HasData("SELECT 1 FROM RESystem_Result")); }
            grid.ClearSelection();
            grid.CurrentCell = null;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateSelection();
        }

        private bool HasData(string sql)
        {
            return Program.DB.querySQL(DB.type.ProjDB, sql + " LIMIT 1").Length > 0;
        }

        private void AddElement(FormID id, string name, bool input, string rule, string element)
        {
            string sql = before ? "SELECT 1 FROM FinalEnergy_Result_Rule WHERE 월='연간' AND 연료='전체' AND 검토유형 IN (" + rule + ")" : "SELECT 1 FROM FinalEnergy_Result_Element WHERE 검토유형 IN (" + element + ")";
            bool ready = input && HasData(sql + " AND 총에너지소요량 IS NOT NULL AND 총에너지소요량<>''");
            AddReport(id, "요소기술", name, ready, input && !ready ? "미계산" : "");
        }

        private void AddAlgorithm(FormID id, string name, string form, string result, string key, string value)
        {
            string filter = id == FormID.Algorithm_AHUSystem ? " WHERE 유형='공조기'" : "";
            string input = "SELECT " + key + " FROM " + form + filter;
            int count = Program.DB.querySQL(DB.type.ProjDB, input).Length;
            // 월별 표가 완성된 존과 계통만 전달한다. 0은 정상적인 계산값이다.
            string sql = input + (filter == "" ? " WHERE " : " AND ") + key + " IN (SELECT " + key + " FROM " + result + " WHERE " + value + " IS NOT NULL AND " + value + "<>'' AND 월<>'연간' GROUP BY " + key + " HAVING COUNT(DISTINCT 월)=12)";
            if (id == FormID.PrintReport_HCneed) { sql += " ORDER BY 존번호"; }
            string[][] numbers = Program.DB.querySQL(DB.type.ProjDB, sql);
            string status = count == 0 ? "대상 없음" : numbers.Length == 0 ? "미계산" : numbers.Length + "/" + count + "건 계산 완료";
            AddReport(id, "알고리즘", name, numbers.Length > 0, status, numbers);
        }

        private void AddReport(FormID id, string group, string name, bool ready, string status = "", string[][] numbers = null)
        {
            int index = ReportPrint_dataGridView.Rows.Add(ready, group, name, status == "" ? (ready ? "계산 완료" : "대상 없음") : status);
            DataGridViewRow row = ReportPrint_dataGridView.Rows[index];
            row.Tag = id;
            row.Cells[2].Tag = numbers;
            row.Cells[0].ReadOnly = !ready;
            if (!ready) { row.DefaultCellStyle.ForeColor = SystemColors.GrayText; }
        }

        private Boolean datagridviewDesign(DataGridViewCell cell, int column, int row)
        {
            cell.Style.BackColor = row % 2 == 1 ? SystemColors.InactiveBorder : Color.White;
            cell.Style.ForeColor = ReportPrint_dataGridView.Rows[row].Cells[0].ReadOnly ? SystemColors.GrayText : Color.Black;
            cell.Style.SelectionBackColor = cell.Style.BackColor;
            cell.Style.SelectionForeColor = cell.Style.ForeColor;
            return true;
        }

        private void ReportPrint_dataGridView_Paint(object sender, PaintEventArgs e)
        {
            Rectangle header = ReportPrint_dataGridView.GetCellDisplayRectangle(0, -1, true);
            Check_checkBox.Location = new Point(header.X + (header.Width - Check_checkBox.Width) / 2, header.Y + (header.Height - Check_checkBox.Height) / 2);
        }

        private void Check_checkBox_Click(object sender, EventArgs e)
        {
            bool check = Check_checkBox.CheckState != CheckState.Checked;
            ReportPrint_dataGridView.CurrentCell = null;
            for (int i = 0; i < ReportPrint_dataGridView.Rows.Count; i++)
            {
                DataGridViewCell cell = ReportPrint_dataGridView.Rows[i].Cells[0];
                if (!cell.ReadOnly) { cell.Value = check; }
            }
            UpdateSelection();
        }

        private void ReportPrint_dataGridView_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) { return; }
            DataGridViewCell cell = ReportPrint_dataGridView.Rows[e.RowIndex].Cells[0];
            if (cell.ReadOnly) { return; }
            cell.Value = !(cell.Value is true);
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            int count = 0;
            int total = 0;
            for (int i = 0; i < ReportPrint_dataGridView.Rows.Count; i++)
            {
                DataGridViewCell cell = ReportPrint_dataGridView.Rows[i].Cells[0];
                if (!cell.ReadOnly)
                {
                    total++;
                    if (cell.Value is true) { count++; }
                }
            }
            Check_checkBox.Enabled = total > 0;
            Check_checkBox.CheckState = count == 0 ? CheckState.Unchecked : count == total ? CheckState.Checked : CheckState.Indeterminate;
            ReportPrint_dataGridView.ClearSelection();
            ReportPrint_dataGridView.Invalidate();
            Print_button.Enabled = false;
            previewRequest?.Cancel();
            Preview_label.Text = count == 0 ? "" : "미리보기 준비 중";
            Preview_label.Visible = true;
            Preview_label.BringToFront();
            if (count == 0)
            {
                webView21.Visible = false;
                return;
            }
            webView21.Visible = true;
            _ = UpdatePreview();
        }

        private async Task UpdatePreview()
        {
            using CancellationTokenSource request = new CancellationTokenSource();
            previewRequest = request;
            CancellationToken token = request.Token;
            try
            {
                // 연속 선택은 마지막 상태로 한 번만 그린다.
                await Task.Delay(200, token);
                await webView21.EnsureCoreWebView2Async(null);
                token.ThrowIfCancellationRequested();
                CoreWebView2 core = webView21.CoreWebView2;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;

                // 앞서 요청한 문서에서 늦게 도착한 완료 메시지는 받지 않는다.
                string url = "http://localhost:3000/print/print1.html?batch=" + Guid.NewGuid().ToString("N");
                TaskCompletionSource<string> ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                void OnJSMessage(object sender, CoreWebView2WebMessageReceivedEventArgs args)
                {
                    if (args.Source == url) { ready.TrySetResult(args.TryGetWebMessageAsString()); }
                }

                core.WebMessageReceived += OnJSMessage;
                try
                {
                    core.Navigate(url);
                    string message = await ready.Task.WaitAsync(TimeSpan.FromSeconds(15), token);
                    token.ThrowIfCancellationRequested();
                    if (message != "ready") { throw new InvalidOperationException(message); }

                    // 레포트 하나가 실패하면 "출력 오류"로 표시하고 나머지는 계속 만든다.
                    List<DataGridViewRow> printRows = new List<DataGridViewRow>();
                    for (int i = 0; i < ReportPrint_dataGridView.Rows.Count; i++)
                    {
                        DataGridViewRow row = ReportPrint_dataGridView.Rows[i];
                        if (!row.Cells[0].ReadOnly && row.Cells[0].Value is true)
                        {
                            string script = null;
                            try
                            {
                                script = MainContents.Instance.GetReportScript((FormID)row.Tag, before, (string[][])row.Cells[2].Tag);
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"레포트 인쇄 오류({row.Cells[2].Value}): {ex.Message}");
                            }

                            string added = "";
                            if (!string.IsNullOrEmpty(script))
                            {
                                added = await core.ExecuteScriptAsync(script);
                                token.ThrowIfCancellationRequested();
                            }

                            if (added == "true") { printRows.Add(row); }
                            else { row.Cells[3].Value = "출력 오류"; }
                        }
                    }
                    if (printRows.Count == 0) { throw new InvalidOperationException("출력할 수 있는 레포트가 없습니다."); }

                    ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                    await core.ExecuteScriptAsync("printReports()");
                    message = await ready.Task.WaitAsync(TimeSpan.FromSeconds(90), token);
                    token.ThrowIfCancellationRequested();

                    // 완료 메시지 형식: complete+실패한 레포트 순번+...
                    string[] result = message.Split('+');
                    if (result[0] != "complete") { throw new InvalidOperationException(message); }
                    for (int i = 1; i < result.Length; i++)
                    {
                        printRows[int.Parse(result[i])].Cells[3].Value = "출력 오류";
                    }
                    if (result.Length - 1 == printRows.Count) { throw new InvalidOperationException("출력할 수 있는 레포트가 없습니다."); }
                    Preview_label.Visible = false;
                    Print_button.Enabled = true;
                }
                finally
                {
                    if (!webView21.IsDisposed) { core.WebMessageReceived -= OnJSMessage; }
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested && !IsDisposed)
                {
                    Preview_label.Text = ex is TimeoutException ? "인쇄 화면 응답 시간이 초과되었습니다." : ex.Message;
                }
            }
            finally
            {
                if (previewRequest == request) { previewRequest = null; }
            }
        }

        private void Print_button_Click(object sender, EventArgs e)
        {
            if (Print_button.Enabled) { webView21.CoreWebView2.ShowPrintUI(); }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            previewRequest?.Cancel();
            base.OnFormClosed(e);
        }
    }
}
