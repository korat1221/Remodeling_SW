using main.contentslist;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using main.subcontents;
using main.subcontents.ConstructionWall;
using main.subcontents.ConstructionCW;
using System.Net;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using static System.ComponentModel.Design.ObjectSelectorEditor;
using Microsoft.Web.WebView2.Core;
using System.Collections; 
using System.Security.Cryptography;
using main.info;
using System.Security.Policy;

namespace main.contents
{
    public partial class ConstructionWall : Form, IConfirmable
    {
        String WallNum, WallName, Type, check_Type, OldWall, CWName, UMethod, DiIndi, StructureType, check_StructureType, TBType, TBName, Color_Envelope, ISO_KS, LinearPoint;
        double A, B, C, PsiKai, PerArea;
        double Rse, Rsi, dtot, Rtot, dins, check_dins;
        double OldWall_R, CW_R;
        double α, Uvalue, dU, Ueff;
        String[][] Old;
        int SelectRow;
        String[] Material = new String[10];
        double[] Material_d = new double[10];//두께
        double[] Material_λ = new double[10];
        double[] Material_R = new double[10];
        double[] Material_T = new double[12]; //온도
        bool scriptable = false;

        public ConstructionWall()
        {
            InitializeComponent(); this.Font = new Font(UTIL.Families[0], 9.75F, FontStyle.Regular);
            new StackedHeaderDecorator(Ucalc_dataGridView, DataGridViewAutoSizeColumnsMode.Fill, Ucalc_dataGridView_RowHandle);

            string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "메뉴아이콘", "하위메뉴아이콘", "하위메뉴명 = '외벽'");
            if (Image.Length > 0)
            {
                Icon_pictureBox.Load(Program.gPath + Image[0][0]);
                Icon_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            }
            string[][] value = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호", "");
            if (value.Length > 0)
            {
                if (value[0][0] == "1")
                {
                    radioButton1.Checked = true;
                    radioButton2.Enabled = false;
                    radioButton3.Enabled = false;
                    radioButton4.Enabled = false;
                    radioButton5.Enabled = false;
                    radioButton6.Enabled = false;
                }
                else if (value[0][0] == "4")
                {
                    radioButton1.Enabled = false;
                    radioButton2.Checked = true;
                    radioButton3.Enabled = false;
                    radioButton4.Enabled = false;
                    radioButton5.Enabled = false;
                    radioButton6.Enabled = false;
                }
            }
            //외장재색 콤보박스
            Program.UTIL.FillComboBox(DB.type.BaseDB_HCneed, Color_comboBox, "외벽", "외장재색", "1");
            //직접간접 콤보박스
            DiIndi_comboBox.Items.Clear();
            DiIndi_comboBox.Items.Add("직접외기");
            DiIndi_comboBox.Items.Add("간접외기");
            DiIndi_comboBox.Items.Add("지면");
            DiIndi2_comboBox.Items.Clear();
            DiIndi2_comboBox.Items.Add("직접외기");
            DiIndi2_comboBox.Items.Add("간접외기");
            DiIndi2_comboBox.Items.Add("지면");
            DiIndi2_comboBox.Items.Add("통기층");
            //표면열전달저항기준 콤보박스 
            Program.UTIL.FillComboBox(DB.type.BaseDB_HCneed, ISO_KS_comboBox, "외벽", "실내외표면열전달저항", "1");
            Load_table();
            webView21.Source = new Uri(Program.gPath + "transmit.html", true);
            InitializeAsync();
        }
        async void InitializeAsync()
        {
            await webView21.EnsureCoreWebView2Async(null);
            webView21.CoreWebView2.NavigationCompleted += OnNaviCompleted;
        }

        void OnNaviCompleted(object sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            scriptable = true;

            runScript("drawWall([{\"cate\":-1,\"width\": 80,\"temper\": 20},{\"cate\":2,\"width\": 80,\"temper\":-5},{\"cate\":-1,\"width\": 80,\"temper\": -5.000000000000002}])");

        }
        public void runScript(string script)
        {
            if (scriptable)
            {
                webView21.CoreWebView2.ExecuteScriptAsync(script);
            }
        }

        private bool Ucalc_dataGridView_RowHandle(DataGridViewCell cell, int column, int row)
        {
            if (Ucalc_dataGridView.Rows[row].Cells[2].Value != null && Ucalc_dataGridView.Rows[row].Cells[2].Value.ToString() == "기존외벽")
            {
                if (column == 4)
                {
                    cell.Style.BackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.ForeColor = Color.Black;
                    cell.Style.SelectionBackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.SelectionForeColor = Color.Black;
                    return true;
                }
                else { return false; }
            }
            if (Ucalc_dataGridView.Rows[row].Cells[2].Value != null && Ucalc_dataGridView.Rows[row].Cells[2].Value.ToString() == "덧댐커튼월")
            {
                if (column == 4)
                {
                    cell.Style.BackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.ForeColor = Color.Black;
                    cell.Style.SelectionBackColor = Color.FromArgb(255, 255, 255);
                    cell.Style.SelectionForeColor = Color.Black;
                    return true;
                }
                else { return false; }
            }
            if (column == 6)
            {
                cell.Style.BackColor = Color.FromArgb(255, 255, 255);
                return true;
            }
            else return false;
        }

        private void GeneralPanel_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            ControlPaint.DrawBorder(e.Graphics, p.DisplayRectangle, System.Drawing.SystemColors.Control, ButtonBorderStyle.Solid);
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            ControlPaint.DrawBorder(e.Graphics, p.DisplayRectangle, System.Drawing.SystemColors.Control, ButtonBorderStyle.Solid);

        }
        private void Name_textBox_TextChanged(object sender, EventArgs e)
        {
            if (Name_textBox.Text != null)
            {
                WallName = Name_textBox.Text.ToString();
            }
        }

        private void radioButton1_CheckedChanged_1(object sender, EventArgs e)
        {
            Type = "기존외벽";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void radioButton2_CheckedChanged_1(object sender, EventArgs e)
        {
            Type = "신규";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void radioButton3_CheckedChanged_1(object sender, EventArgs e)
        {
            Type = "철거 후 신규";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void radioButton4_CheckedChanged(object sender, EventArgs e)
        {
            Type = "외부덧댐";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {
            Type = "내부덧댐";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void radioButton6_CheckedChanged(object sender, EventArgs e)
        {
            Type = "커튼월덧댐";
            Type_textBox.Text = Type;
            Changed_Type(Type);
            Load_WallType_image(Type);
        }

        private void Changed_Type(String Type)
        {
            Uvalue_comboBox.Items.Clear();
            StructureType_comboBox.Items.Clear();

            switch (Type)
            {
                case "기존외벽":
                    Uvalue_comboBox.Items.Add("계산");
                    Uvalue_comboBox.Items.Add("법규");
                    Uvalue_comboBox.Items.Add("진단");
                    StructureType_comboBox.Items.Add("경량철골조");
                    StructureType_comboBox.Items.Add("목구조");
                    StructureType_comboBox.Items.Add("콘크리트조");
                    OldWall_label.Visible = false;
                    OldWall_comboBox.Visible = false;
                    CW_label.Visible = false;
                    CW_comboBox.Visible = false;
                    break;

                case "신규":
                    Uvalue_comboBox.Items.Add("계산");
                    Uvalue_comboBox.Items.Add("법규");
                    StructureType_comboBox.Items.Add("경량철골조");
                    StructureType_comboBox.Items.Add("목구조");
                    StructureType_comboBox.Items.Add("콘크리트조");
                    OldWall_label.Visible = false;
                    OldWall_comboBox.Visible = false;
                    CW_label.Visible = false;
                    CW_comboBox.Visible = false;
                    break;

                case "철거 후 신규":
                    Uvalue_comboBox.Items.Add("계산");
                    Uvalue_comboBox.Items.Add("법규");
                    StructureType_comboBox.Items.Add("기존외벽");
                    StructureType_comboBox.Items.Add("경량철골조");
                    StructureType_comboBox.Items.Add("목구조");
                    StructureType_comboBox.Items.Add("콘크리트조");
                    OldWall_label.Visible = true;
                    OldWall_comboBox.Visible = true;
                    Load_OldWall(Type);
                    CW_label.Visible = false;
                    CW_comboBox.Visible = false;
                    break;

                case "외부덧댐":
                    Uvalue_comboBox.Items.Add("계산");
                    StructureType_comboBox.Items.Add("기존외벽");
                    OldWall_label.Visible = true;
                    OldWall_comboBox.Visible = true;
                    Load_OldWall(Type);
                    CW_label.Visible = false;
                    CW_comboBox.Visible = false;
                    break;

                case "내부덧댐":
                    Uvalue_comboBox.Items.Add("계산");
                    StructureType_comboBox.Items.Add("기존외벽");
                    OldWall_label.Visible = true;
                    OldWall_comboBox.Visible = true;
                    Load_OldWall(Type);
                    CW_label.Visible = false;
                    CW_comboBox.Visible = false;
                    break;

                case "커튼월덧댐":
                    Uvalue_comboBox.Items.Add("계산");
                    StructureType_comboBox.Items.Add("기존외벽");
                    OldWall_label.Visible = true;
                    OldWall_comboBox.Visible = true;
                    Load_OldWall(Type);
                    Load_OldCW(Type);
                    CW_label.Visible = true;
                    CW_comboBox.Visible = true;
                    break;
            }

            Uvalue_comboBox.SelectedIndex = 0;
        }

        //기존 외벽 리스트 불러오기 
        private void Load_OldWall(String Type)
        {
            string def_value;
            String[][] Table;

            if (Type == "철거 후 신규" || Type == "외부덧댐" || Type == "내부덧댐" || Type == "커튼월덧댐")
            {
                def_value = "Type = '기존외벽'";
                Table = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "명칭", def_value);
            }
            else
            {
                def_value = "Type = ''";
                Table = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "명칭", def_value);
            }
            if (Table.Length > 0)
            {
                int i = -1;
                DataTable sources = new DataTable();
                sources.Columns.Add("Text");
                sources.Columns.Add("Value");
                sources.Columns.Add("ID");

                while (++i < Table.Length)
                {
                    DataRow dr = sources.NewRow();
                    dr["Text"] = Table[i][0];
                    sources.Rows.Add(dr);
                }

                OldWall_comboBox.DataSource = sources.DefaultView;
                OldWall_comboBox.DisplayMember = "Text";
                for (i = 0; i < OldWall_comboBox.Items.Count; i++)
                {
                    var arr = ((DataRowView)OldWall_comboBox.Items[i]).Row.ItemArray;
                    if (arr.Length > 1 && arr[1].ToString() == def_value)
                    {
                        OldWall_comboBox.SelectedIndex = i;
                        break;
                    }
                }
            }
        }
        private void OldWall_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            DataRowView? item = OldWall_comboBox.SelectedItem as DataRowView;
            if (item != null)
            {
                OldWall = item.Row.ItemArray[0].ToString();
                string[][] OldWall_U = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "열관류율", "명칭 = '" + OldWall + "'");
                if (OldWall_U.Length > 0)
                {
                    OldWall_R = 1 / Program.UTIL.ToDoubleOrZero(OldWall_U[0][0]);
                    Add_OldWall();
                }
            }
            else { }

        }

        //기존 커튼월창 리스트 불러오기 
        private void Load_OldCW(String Type)
        {
            string def_value;
            String[][] Table;

            if (Type == "커튼월덧댐")
            {
                def_value = "Type = '기존 커튼월창'";
                Table = Program.DB.getValue(DB.type.ProjDB, "ConstructionCW", "명칭", def_value);
            }
            else
            {
                def_value = "Type = ''";
                Table = Program.DB.getValue(DB.type.ProjDB, "ConstructionCW", "명칭", def_value);
            }
            if (Table.Length > 0)
            {
                int i = -1;
                DataTable sources = new DataTable();
                sources.Columns.Add("Text");
                sources.Columns.Add("Value");
                sources.Columns.Add("ID");

                while (++i < Table.Length)
                {
                    DataRow dr = sources.NewRow();
                    dr["Text"] = Table[i][0];
                    sources.Rows.Add(dr);
                }

                CW_comboBox.DataSource = sources.DefaultView;
                CW_comboBox.DisplayMember = "Text";
                //for (i = 0; i < OldWall_comboBox.Items.Count; i++)
                //{
                //    var arr = ((DataRowView)CW_comboBox.Items[i]).Row.ItemArray;
                //    if (arr.Length > 1 && arr[1].ToString() == def_value)
                //    {
                //        CW_comboBox.SelectedIndex = i;
                //        break;
                //    }
                //}
            }
        }

        private void CW_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            DataRowView? item = CW_comboBox.SelectedItem as DataRowView;
            if (item != null)
            {
                CWName = item.Row.ItemArray[0].ToString();
                string[][] CW_U = Program.DB.getValue(DB.type.ProjDB, "ConstructionCW", "패널부분열관류율", "명칭 = '" + CWName + "'");
                if (CW_U.Length > 0)
                {
                    CW_R = 1 / Program.UTIL.ToDoubleOrZero(CW_U[0][0]);
                    Add_CW();
                }
            }
            else { }
        }

        private void Load_WallType_image(String Type)
        {
            string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "외벽유형이미지", "이미지", "외벽유형 = '" + Type + "'");
            WallType_pictureBox.Visible = true;
            WallType_pictureBox.Load(Program.gPath + Image[0][0]);
            WallType_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;

        }

        private void Color_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Color_comboBox.SelectedItem != null)
            {
                Color_Envelope = Color_comboBox.SelectedItem.ToString();
                String[][] value = Program.DB.getValue(DB.type.BaseDB_HCneed, "흡수율", "흡수율", "외장재색 = '" + Color_Envelope + "'");
                if (value.Length > 0)
                {
                    α = Program.UTIL.ToDoubleOrZero(value[0][0]);
                    α_textBox.Text = String.Format("{0:F1}", α);
                    α2_textBox.Text = String.Format("{0:F1}", α);
                }
            }
        }
        private void Uvalue_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Uvalue_comboBox.SelectedItem != null)
            {
                UMethod = Uvalue_comboBox.SelectedItem.ToString();
                Act_UcWMethod();
                Calc_Ueff();
            }
        }

        private void Act_UcWMethod()
        {
            U_textBox.ReadOnly = UMethod != "진단";
            Material_dtot_textBox.Visible = UMethod == "계산";
            Material_Rtot_textBox.Visible = UMethod == "계산";
            if (UMethod == "계산")
            {
                tabControl1.SelectedTab = tabControl1.TabPages["Ucalc_tabPage"];
                U_textBox.Enabled = false;
                U_textBox.BorderStyle = BorderStyle.None;
                DiIndi_comboBox.Visible = false;
                Ucalc_dataGridView.Show();
                Ucalc_tabPage.Enabled = true;
                webView21.Visible = true;
            }
            else if (UMethod == "법규")
            {
                Rule_U();
                U_textBox.Enabled = false;
                U_textBox.BorderStyle = BorderStyle.None;
                DiIndi_comboBox.Visible = true;
                Ucalc_dataGridView.Hide();
                Ucalc_tabPage.Enabled = false;
                webView21.Visible = false;
            }
            else if (UMethod == "진단")
            {
                U_textBox.Enabled = true;
                U_textBox.Text = "";
                U_textBox.BorderStyle = BorderStyle.FixedSingle;
                DiIndi_comboBox.Visible = true;
                Ucalc_dataGridView.Hide();
                Ucalc_tabPage.Enabled = false;
                webView21.Visible = false;
                U_textBox_TextChanged(U_textBox, EventArgs.Empty);
            }
        }

        private void U_textBox_TextChanged(object sender, EventArgs e)
        {
            if (UMethod == "진단")
            {
                Uvalue = Program.UTIL.ToDoubleOrZero(U_textBox.Text);
                if (Uvalue <= 0 || !double.IsFinite(Uvalue))
                {
                    Uvalue = 0;
                    dins = 0;
                    Ueff = 0;
                    Ueff_textBox.Text = "";
                    Ueff2_textBox.Text = "";
                    return;
                }
                dins = (1 / Uvalue) * 0.04 * 1000;
                Calc_dU();
                Calc_Ueff();
            }
        }

        // 진단 열관류율 직접입력: 클릭하면 숫자만 남기고, 나가면 단위를 다시 붙인다.
        private void U_textBox_Enter(object sender, EventArgs e)
        {
            if (UMethod == "진단" && Uvalue > 0)
            {
                U_textBox.Text = string.Format("{0:F3}", Uvalue);
            }
        }
        private void U_textBox_Leave(object sender, EventArgs e)
        {
            if (UMethod == "진단" && Uvalue > 0)
            {
                U_textBox.Text = string.Format("{0:F3}", Uvalue) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
            }
        }


        private void DiIndi_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DiIndi_comboBox.SelectedItem != null)
            {
                DiIndi = DiIndi_comboBox.SelectedItem.ToString();
                Rule_U();
                Calc_Ueff();
            }
        }

        private void ISO_KS_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ISO_KS_comboBox.SelectedItem != null)
            {
                ISO_KS = ISO_KS_comboBox.SelectedItem.ToString();
                Calc_RseRsi();
                Calc_Ueff();
            }
        }

        private void DiIndi2_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DiIndi2_comboBox.SelectedItem != null)
            {
                DiIndi = DiIndi2_comboBox.SelectedItem.ToString();
                Calc_RseRsi();
                Calc_Ueff();
            }
        }
        private void StructureType_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (StructureType_comboBox.SelectedItem != null)
            {
                StructureType = StructureType_comboBox.SelectedItem.ToString();
                //구조 유형 다시 선택했을 경우 

                if (check_StructureType != null)
                {
                    if (StructureType != check_StructureType)
                    {
                        MessageBox.Show("열교 종류를 다시 선택하세요.");
                        TBName = "";
                        TBName_textBox.Text = TBName;
                        A = 0; B = 0; C = 0; PsiKai = 0;
                        Calc_dU();
                    }
                }
                else { }

                Calc_dU();
                Calc_Ueff();
            }
        }

        private void TB_button_Click(object sender, EventArgs e)
        {
            if (StructureType == null)
            {
                MessageBox.Show("구조유형부터 선택하세요.");
            }
            else if (Type == "커튼월덧댐")
            {
                MessageBox.Show("커튼월덧댐일 경우 열교 평가는 하지 않습니다.");
                TBName_textBox.Text = "열교없음";
            }
            else if (Type == "기존외벽")
            {
                MessageBox.Show("기존 외벽일 경우 열교 평가는 하지 않습니다.");
                TBName_textBox.Text = "열교없음";
            }
            else
            {
                if (UMethod == "계산" && Rtot == 0)
                {
                    MessageBox.Show("열관류율부터 계산하세요.");
                }
                else if (UMethod == "계산" && dins == 0)
                {
                    MessageBox.Show(dins.ToString());
                    MessageBox.Show("단열재가 없으므로 열교 평가는 하지 않습니다.");
                    TBName_textBox.Text = "열교없음";
                }
                else
                {
                    Wall_TB TB_form = new Wall_TB(Type, StructureType, dins);
                    DialogResult result = TB_form.ShowDialog();
                    if (result == DialogResult.OK)
                    {
                        TBName = TB_form.Select_TB[1];
                        TBName_textBox.Text = TBName;
                        check_StructureType = TB_form.Select_TB[2];
                        TBType = TB_form.Select_TB[3];
                        A = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[4]);
                        B = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[5]);
                        C = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[6]);
                        PerArea = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[7]);
                        if (PerArea != 0)
                        { PerArea_textBox.Text = string.Format("{0:F3}", PerArea) + (LinearPoint == "점형" ? " EA/m" : " m/m") + Program.UTIL.Subscript(2, true); }

                        check_Type = TB_form.Select_TB[8];
                        check_dins = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[9]);
                        dU = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[10]);   // TB_form.Select_TB[12]
                        dU_textBox.Text = string.Format("{0:F3}", dU) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";

                        if (PerArea_textBox.Text != "" && PerArea != 0)
                        { dU2_textBox.Text = string.Format("{0:F3}", dU) + " W/m" + Program.UTIL.Subscript(2, true) + "·K"; }

                        LinearPoint = TB_form.Select_TB[11];
                        PsiKai = Program.UTIL.ToDoubleOrZero(TB_form.Select_TB[12]);

                        if (PerArea_textBox.Text != "" && PerArea != 0)
                        { PsiKai_textBox.Text = string.Format("{0:F3}", PsiKai) + (LinearPoint == "점형" ? " W/K" : " W/mK"); }

                        tabControl1.SelectedTab = tabControl1.TabPages["dU_tabPage"];
                        if (LinearPoint == "점형")
                        {
                            PerArea_label1.Text = "적용개수";
                            PsiKai_label1.Text = "점형열교 열관류율";
                            dU_label3.Text = "1D 열교가산치";


                        }
                        else
                        {
                            PerArea_label1.Text = "적용길이";
                            PsiKai_label1.Text = "선형열교 열관류율";
                            dU_label3.Text = "1D 열교가산치";
                        }

                        Load_TB_Image();
                    }
                }
            }
            Calc_Ueff();
        }

        private void Load_TB_Image()
        {
            if (LinearPoint == "점형")
            {
                if (TBType != "")
                {
                    string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "외벽점형열교이미지", "이미지_구조유형", "열교유형 = '" + TBType + "'");
                    if (Image.Length > 0)
                    {
                        pictureBox1.Visible = true;
                        pictureBox1.Load(Program.gPath + Image[0][0]);
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }

                if (TBType != "" && TBName != "")
                {
                    string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "외벽점형열교이미지", "이미지_고정유형", "제품명 = '" + TBName + "' And 열교유형 = '" + TBType + "'");
                    if (Image.Length > 0)
                    {
                        pictureBox2.Visible = true;
                        pictureBox2.Load(Program.gPath + Image[0][0]);
                        pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }

            }
            else if (LinearPoint == "선형")
            {
                if (TBType != "")
                {
                    string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "외벽선형열교이미지", "이미지_구조유형", "열교유형 = '" + TBType + "'");
                    if (Image.Length > 0)
                    {
                        pictureBox1.Visible = true;
                        pictureBox1.Load(Program.gPath + Image[0][0]);
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
                if (TBType != "" && TBName != "")
                {
                    string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "외벽선형열교이미지", "이미지_고정유형", "제품명 = '" + TBName + "' And 열교유형 = '" + TBType + "'");
                    if (Image.Length > 0)
                    {
                        pictureBox2.Visible = true;
                        pictureBox2.Load(Program.gPath + Image[0][0]);
                        pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
            }
            else { }

        }

        private void Load_table()
        {

            DataGridViewCheckBoxColumn checkBoxColumn = new DataGridViewCheckBoxColumn();
            Ucalc_dataGridView.Columns.Clear();
            checkBoxColumn.HeaderText = "선택";
            checkBoxColumn.Name = "check";
            Ucalc_dataGridView.Columns.Add(checkBoxColumn);

            Ucalc_dataGridView.Columns.Add("A1", "번호");
            Ucalc_dataGridView.Columns.Add("A2", "구분");
            Ucalc_dataGridView.Columns.Add("A3", "재료명         ");
            Ucalc_dataGridView.Columns.Add("A4", "열전도율.[W/m·K]");
            Ucalc_dataGridView.Columns.Add("A5", "두께.[mm]");
            Ucalc_dataGridView.Columns.Add("A6", "열저항.[m2·K/W]");
            Ucalc_dataGridView.Columns.Add("A7", "Color");
            Ucalc_dataGridView.Columns[0].Width = 40;
            Ucalc_dataGridView.Columns[1].Width = 40;
            Ucalc_dataGridView.Columns[2].Width = 70;
            Ucalc_dataGridView.Columns[3].Width = 130;
            Ucalc_dataGridView.Columns[4].Width = 70;
            Ucalc_dataGridView.Columns[6].Width = 70;
            Ucalc_dataGridView.Columns[7].Visible = false;

            //Ucalc_dataGridView.Columns[1].HeaderText = "번호";
            //Ucalc_dataGridView.Columns[2].HeaderText = "구분";
            //Ucalc_dataGridView.Columns[3].HeaderText = "재료명";
            //Ucalc_dataGridView.Columns[4].HeaderText = "열전도율" + Environment.NewLine + "[W/m·K]";
            //Ucalc_dataGridView.Columns[5].HeaderText = "두께" + Environment.NewLine + "[mm]";
            //Ucalc_dataGridView.Columns[6].HeaderText = "열저항" + Environment.NewLine + "[m2·K/W]";

        }
        private void Add_OldWall()
        {
            for (int k = 0; k < Ucalc_dataGridView.RowCount; k++)
            {
                if (Ucalc_dataGridView.Rows[k].Cells[2].Value == "기존외벽")
                {
                    Ucalc_dataGridView.Rows.Remove(Ucalc_dataGridView.Rows[k]);
                }
                else { }
            }

            int nRow = Ucalc_dataGridView.Rows.Add();
            Ucalc_dataGridView.Rows[nRow].Cells[2].Value = "기존외벽";
            Ucalc_dataGridView.Rows[nRow].Cells[3].Value = OldWall;
            string[][] value = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "두께합계", "명칭 ='" + OldWall + "'");
            if (value.Length > 0)
            {
                Ucalc_dataGridView.Rows[nRow].Cells[5].Value = Program.UTIL.ToDoubleOrZero(value[0][0]).ToString("0");
            }
            Ucalc_dataGridView.Rows[nRow].Cells[6].Value = string.Format("{0:F2}", OldWall_R);
            Load_Material_Num();
            Array.Clear(Material, 0, 10);
            Array.Clear(Material_d, 0, 10);
            Array.Clear(Material_λ, 0, 10);
            Array.Clear(Material_R, 0, 10);
            Array.Clear(Material_T, 0, 12);
            Calc_U();
        }

        private void Add_CW()
        {
            for (int k = 0; k < Ucalc_dataGridView.RowCount; k++)
            {
                if (Ucalc_dataGridView.Rows[k].Cells[2].Value == "덧댐커튼월")
                {
                    Ucalc_dataGridView.Rows.Remove(Ucalc_dataGridView.Rows[k]);
                }
                else { }
            }

            int nRow = Ucalc_dataGridView.Rows.Add();
            Ucalc_dataGridView.Rows[nRow].Cells[2].Value = "덧댐커튼월";
            Ucalc_dataGridView.Rows[nRow].Cells[3].Value = CWName;
            Ucalc_dataGridView.Rows[nRow].Cells[5].Value = 150;
            Ucalc_dataGridView.Rows[nRow].Cells[6].Value = string.Format("{0:F2}", CW_R);
            Load_Material_Num();
            Array.Clear(Material, 0, 10);
            Array.Clear(Material_d, 0, 10);
            Array.Clear(Material_λ, 0, 10);
            Array.Clear(Material_R, 0, 10);
            Array.Clear(Material_T, 0, 12);
            Calc_U();

        }

        private void AddMaterial_button_Click(object sender, EventArgs e)
        {
            MaterialDB form = new MaterialDB();
            DialogResult result = form.ShowDialog();
            if (Ucalc_dataGridView.Rows.Count < 10)
            {
                if (result == DialogResult.OK)
                {
                    int nRow = Ucalc_dataGridView.Rows.Add();
                    Ucalc_dataGridView.Rows[nRow].Cells[2].Value = form.Select[10];
                    Ucalc_dataGridView.Rows[nRow].Cells[3].Value = form.Select[1];
                    Ucalc_dataGridView.Rows[nRow].Cells[4].Value = form.Select[4];
                    // Ucalc_dataGridView.Rows[nRow].Cells[5].Style.BackColor = SystemColors.Info;
                    //         Ucalc_dataGridView.Rows[nRow].Cells[6].Style.BackColor = SystemColors.Window;

                    string[][] Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "열전도율", "색상", "재료명 = '" + form.Select[1] + "'");

                    if (Value.Length > 0)
                    {
                        Ucalc_dataGridView.Rows[nRow].Cells[7].Value = Value[0][0];
                    }
                    else
                    {
                        if (Ucalc_dataGridView.Rows[nRow].Cells[2].Value != null)
                        {
                            switch (Ucalc_dataGridView.Rows[nRow].Cells[2].Value.ToString())
                            {
                                case "기존외벽":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                    break;
                                case "기존지붕":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                    break;
                                case "기존바닥":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                    break; ;
                                case "덧댐커튼월":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "99CCFF";
                                    break; ;
                                case "공기층":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "FFFFFF";
                                    break; ;
                                case "단열재":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "FAEB78";
                                    break; ;
                                case "시멘트모르타르/콘크리트":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "b4b4b4";
                                    break; ;
                                case "벽돌/타일":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "D2691E";
                                    break; ;
                                case "석재":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "A98B59";
                                    break; ;
                                case "보드":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "497649";
                                    break; ;
                                case "목재":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "A06641";
                                    break; ;
                                case "바닥재":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "828282";
                                    break; ;
                                case "방습재료":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "a0a0a0";
                                    break; ;
                                case "벽지":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "497649";
                                    break; ;
                                case "금속계":
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "C8D7FF";
                                    break; ;
                            }
                        }
                    }
                }
                Load_Material_Num();
                Calc_dins();
            }
            else
            {
                MessageBox.Show("열개까지만 생성 가능합니다.");
            }

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                Ucalc_dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
                SelectRow = e.RowIndex;
            }
        }
        private void DeleteMaterial_button_Click(object sender, EventArgs e)
        {
            if (Ucalc_dataGridView.Rows.Count > 0 && Ucalc_dataGridView.CurrentRow != null && !Ucalc_dataGridView.CurrentRow.IsNewRow)
            {
                Ucalc_dataGridView.Rows.Remove(Ucalc_dataGridView.CurrentRow);
                Load_Material_Num();
                Calc_dins();
                Array.Clear(Material, 0, 10);
                Array.Clear(Material_d, 0, 10);
                Array.Clear(Material_λ, 0, 10);
                Array.Clear(Material_R, 0, 10);
                Array.Clear(Material_T, 0, 12);
                Calc_U();
            }
            else
            {
                MessageBox.Show("삭제할 재료를 선택해 주세요.");
            }

        }

        private void MaterialUP_button_Click(object sender, EventArgs e)
        {
            if (Ucalc_dataGridView.CurrentRow.Index <= 0) return;
            int iCurrentRow = Ucalc_dataGridView.CurrentRow.Index;
            DataGridViewRow MoveRow = Ucalc_dataGridView.Rows[iCurrentRow];
            Ucalc_dataGridView.Rows.RemoveAt(iCurrentRow);
            Ucalc_dataGridView.Rows.Insert(iCurrentRow - 1, MoveRow);
            Ucalc_dataGridView.Rows[iCurrentRow - 1].Selected = true;
            Ucalc_dataGridView.CurrentCell = Ucalc_dataGridView[Ucalc_dataGridView.CurrentCell.ColumnIndex, iCurrentRow - 1];
            Load_Material_Num();
        }
        private void MaterialDown_button_Click(object sender, EventArgs e)
        {
            if (Ucalc_dataGridView.CurrentRow.Index < 0 || Ucalc_dataGridView.CurrentRow.Index + 1 == Ucalc_dataGridView.Rows.Count) return;
            int iCurrentRow = Ucalc_dataGridView.CurrentRow.Index;
            DataGridViewRow _dgvRow = Ucalc_dataGridView.Rows[iCurrentRow];
            Ucalc_dataGridView.Rows.RemoveAt(iCurrentRow);
            Ucalc_dataGridView.Rows.Insert(iCurrentRow + 1, _dgvRow);
            Ucalc_dataGridView.Rows[iCurrentRow + 1].Selected = true;
            Ucalc_dataGridView.CurrentCell = Ucalc_dataGridView[Ucalc_dataGridView.CurrentCell.ColumnIndex, iCurrentRow + 1];
            Load_Material_Num();
        }
        private void Load_Material_Num()
        {
            for (int k = 0; k < Ucalc_dataGridView.RowCount; k++)
            {
                Ucalc_dataGridView.Rows[k].Cells[1].Value = (k + 1).ToString();
            }
        }
        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                if (e.ColumnIndex == 5 && Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value?.ToString() != "기존외벽" && Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value?.ToString() != "덧댐커튼월")
                {
                    if (Ucalc_dataGridView.Rows[e.RowIndex].Cells[5].Value != null)
                    {
                        double d = Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[e.RowIndex].Cells[5].Value);
                        if (Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value != null && Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value.ToString() == "공기층")
                        {
                            Calc_Air_Layer(e.RowIndex, d);
                        }
                        double λ = Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[e.RowIndex].Cells[4].Value);
                        double R = d / 1000 / λ;
                        Ucalc_dataGridView.Rows[e.RowIndex].Cells[6].Value = String.Format("{0:F2}", R);
                    }
                }
                else if (e.ColumnIndex == 2)
                {
                    if (Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value != null && Ucalc_dataGridView.Rows[e.RowIndex].Cells[5].Value != null)
                    {
                        if (Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value != null && Ucalc_dataGridView.Rows[e.RowIndex].Cells[2].Value.ToString() == "공기층")
                        {
                            double d = Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[e.RowIndex].Cells[5].Value);
                            Calc_Air_Layer(e.RowIndex, d);
                            double λ = Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[e.RowIndex].Cells[4].Value);
                            double R = d / 1000 / λ;
                            Ucalc_dataGridView.Rows[e.RowIndex].Cells[6].Value = String.Format("{0:F2}", R);
                        }
                    }
                }

                Calc_U();
                Calc_dins();
                Calc_Ueff();
            }

        }


        private void Rule_U()
        {
            if (UMethod == "법규")
            {
                String[][] Date = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "법규시기,지역구분", "");
                String[][] Value;
                String DiIndi_;

                if (DiIndi == "직접외기" || DiIndi == "간접외기")
                {
                    DiIndi_ = DiIndi;
                }
                else if (DiIndi == "통기층")
                {
                    DiIndi_ = "직접외기";
                }
                else
                {
                    DiIndi_ = "간접외기";
                }
                if (Date.Length > 0)
                {
                    if (Type == "기존외벽")
                    {
                        Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "법규열관류율", "열관류율,기준,시기,지역", "구조체 = '외벽' And 시기 = '" + Date[0][0] + "' AND  지역 ='" + Date[0][1] + "'  AND 직접간접 =  '" + DiIndi_ + "'");
                    }
                    else
                    {
                        Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "법규열관류율", "열관류율,기준,시기,지역", "구조체 = '외벽' And 시기 = '2018.09' AND  지역 ='" + Date[0][1] + "'  AND 직접간접 =  '" + DiIndi_ + "'");
                    }
                    if (Value.Length > 0)
                    {
                        if (Type == "기존외벽" && DiIndi == "지면")
                        {
                            Uvalue = 1 / (0.13 + 0 + 150.0 / 1000 / 2.3);
                        }
                        else
                        {
                            Uvalue = Program.UTIL.ToDoubleOrZero(Value[0][0]);
                        }
                        U_textBox.Text = string.Format("{0:F3}", Uvalue) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
                        dins = (1 / Uvalue) * 0.04 * 1000;
                        Calc_dU();
                    }
                    else
                    {
                    }
                }
            }
        }
        private void Calc_RseRsi()
        {
            if (ISO_KS != null && DiIndi != null)
            {
                String[][] RsiValue = Program.DB.getValue(DB.type.BaseDB_HCneed, "표면열전달저항", "저항값", "구조체 ='외벽' And 유형 = '실내' AND 기준 = '" + ISO_KS + "'");
                if (RsiValue.Length > 0)
                {
                    Rsi = Program.UTIL.ToDoubleOrZero(RsiValue[0][0]);
                    Rsi_textBox.Text = string.Format("{0:F3}", Rsi) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";

                }

                String[][] RseValue = Program.DB.getValue(DB.type.BaseDB_HCneed, "표면열전달저항", "저항값", "구조체 ='외벽' And 유형 = '" + DiIndi + "' AND 기준 = '" + ISO_KS + "'");
                if (RseValue.Length > 0)
                {
                    Rse = Program.UTIL.ToDoubleOrZero(RseValue[0][0]);
                    Rse_textBox.Text = string.Format("{0:F3}", Rse) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";

                }

            }
        }
        private void Calc_Air_Layer(int nRow, double d)
        {
            string[][] Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "공기층열저항", "두께,대류열저항", "구조체 = '외벽'");
            double[,] arr_Value = new double[Value.Length, 2];
            double R_up = 0, R_down = 0, d_up = 0, d_down = 0;
            double ha, hr, Ramda_air;
            if (Value.Length > 0)
            {
                for (int k = 0; k < Value.Length; k++)
                {
                    arr_Value[k, 0] = Program.UTIL.ToDoubleOrZero(Value[k][0]);
                    arr_Value[k, 1] = Program.UTIL.ToDoubleOrZero(Value[k][1]);
                }
            }
            for (int k = 0; k < Value.Length; k++)
            {
                if (arr_Value[k, 0] > d)
                {
                    d_down = arr_Value[k - 1, 0];
                    R_down = arr_Value[k - 1, 1];
                    d_up = arr_Value[k, 0];
                    R_up = arr_Value[k, 1];
                    break;
                }
            }

            if (d > arr_Value[Value.Length - 1, 0])
            {
                d_down = arr_Value[Value.Length - 1, 0];
                R_down = arr_Value[Value.Length - 1, 1];
                d_up = arr_Value[Value.Length - 1, 0];
                R_up = arr_Value[Value.Length - 1, 1];
            }

            if (d_up == d_down)
            { ha = 1 / R_up; }
            else { ha = 1 / ((R_up - R_down) / (d_up - d_down) * (d - d_up) + R_up); }

            hr = 5.1 / (1 / 0.9 + 1 / 0.9 - 1);

            //Ramda_air = d / 1000 * (hr + ha);
            Ramda_air = d / 1000 * ha;
            Ucalc_dataGridView.Rows[nRow].Cells[4].Value = String.Format("{0:F2}", Ramda_air);

        }

        private void Calc_U()
        {
            if (UMethod != "계산") { return; }
            if (Ucalc_dataGridView.RowCount > 0)
            {
                dtot = 0;
                Rtot = 0;
                for (int k = 0; k < Ucalc_dataGridView.RowCount; k++)
                {
                    if (Ucalc_dataGridView.Rows[k].Cells[3].Value != null)
                    {
                        Material[k] = Ucalc_dataGridView.Rows[k].Cells[3].Value.ToString();
                    }
                    else { }
                    Material_d[k] = !string.IsNullOrWhiteSpace(Ucalc_dataGridView.Rows[k].Cells[5].Value?.ToString()) ? Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[k].Cells[5].Value) : 0;
                    Material_λ[k] = !string.IsNullOrWhiteSpace(Ucalc_dataGridView.Rows[k].Cells[4].Value?.ToString()) ? Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[k].Cells[4].Value) : 0;
                    Material_R[k] = !string.IsNullOrWhiteSpace(Ucalc_dataGridView.Rows[k].Cells[6].Value?.ToString()) ? Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[k].Cells[6].Value) : 0;
                    dtot += Material_d[k];
                    Rtot += Material_R[k];
                }
                Rtot = Rsi + Rse + Rtot;
                if (Rtot <= 0 || !double.IsFinite(Rtot))
                {
                    runScript("drawWall([])");
                    return;
                }
                double Q = (20 - (-5)) / Rtot;

                Material_T[0] = 20 - Q * Rsi;
                for (int k = 1; k < Ucalc_dataGridView.RowCount + 1; k++)
                {
                    Material_T[k] = (Material_T[k - 1] - Q * Material_R[k - 1]);
                }
                Material_T[Ucalc_dataGridView.RowCount + 1] = Material_T[Ucalc_dataGridView.RowCount] - Q * Rse;

                Material_dtot_textBox.Text = String.Format("{0:F0}", dtot) + " mm";
                Material_Rtot_textBox.Text = String.Format("{0:F2}", Rtot) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";
                Uvalue = 1 / Rtot;
                U_textBox.Text = string.Format("{0:F3}", Uvalue) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";

                int i = 0;
                int count = Ucalc_dataGridView.RowCount + 1;
                string s = "{\"cate\":\"---\",\"bgcolor\":\"FFFFFF\",\"width\": 50,\"temper\":  " + Material_T[0] + "},";

                while (++i < count)
                {
                    var cate = Ucalc_dataGridView.Rows[i - 1].Cells[2].Value != null ? Ucalc_dataGridView.Rows[i - 1].Cells[2].Value.ToString() : "---";
                    var color = Ucalc_dataGridView.Rows[i - 1].Cells[7].Value != null ? Ucalc_dataGridView.Rows[i - 1].Cells[7].Value.ToString() : "FFFFFF";
                    s += "{\"cate\":\"" + cate + "\",\"bgcolor\":\"" + color + "\",\"width\": " + Material_d[i - 1] + ",\"temper\":  " + Material_T[i] + "},";
                }

                s += "{\"cate\":\"---\",\"bgcolor\":\"FFFFFF\",\"width\": 50,\"temper\":  " + Material_T[i] + "},";

                runScript("drawWall([" + s + "])");

            }
            else { return; }
        }

        private void Calc_dins()
        {
            if (UMethod != "계산") { return; }
            dins = 0;
            for (int k = 0; k < Ucalc_dataGridView.RowCount; k++)
            {
                if (Ucalc_dataGridView.Rows[k].Cells[2].Value != null)
                {
                    if (Ucalc_dataGridView.Rows[k].Cells[2].Value.ToString() == "단열재")
                    {
                        dins += Program.UTIL.ToDoubleOrZero(Ucalc_dataGridView.Rows[k].Cells[5].Value);
                    }

                }
            }
            Calc_dU();

        }

        //단열두께 달라지면 열교가산치 재산정 
        private void Calc_dU()
        {
            if (PerArea_textBox.Text != "" && PerArea != 0)
            {
                PsiKai = (A * Math.Pow(dins, 2) + B * dins + C) / 1000;
                PsiKai_textBox.Text = string.Format("{0:F3}", PsiKai) + (LinearPoint == "점형" ? " W/K" : " W/mK");
                dU = PsiKai * PerArea;
                dU_textBox.Text = string.Format("{0:F3}", dU) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
                dU2_textBox.Text = string.Format("{0:F3}", dU) + " W/m" + Program.UTIL.Subscript(2, true) + "·K";
            }

        }

        private void Calc_Ueff()
        {
            Ueff = dU + Uvalue;
            Ueff_textBox.Text = string.Format("{0:F3}", Ueff) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
            Ueff2_textBox.Text = string.Format("{0:F3}", Ueff) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
        }



        public bool ValidateAndSave(bool isManualSave = false)
        {
            try
            {
                // 명칭 없으면 아직 만들다 만 구조체 → 저장할 것 없음. 화면 전환은 막지 않는다.
                if (Name_textBox.Text == "")
                {
                    if (isManualSave)
                    {
                        MessageBox.Show("명칭을 입력하세요.");
                    }
                    return true;
                }

                // 빠진 항목을 모은다.
                List<string> missing = new List<string>();
                if (Type != "기존외벽" && Type != "커튼월덧댐" && TBName == null)
                {
                    missing.Add("열교");
                }

                // 안내(막지 않음) + 미입력 목록을 '+'로 이어 DB에 저장한다.
                if (missing.Count > 0)
                {
                    MessageBox.Show(string.Join(", ", missing) + " 항목이 비어 있습니다.");
                }
                Save(string.Join("+", missing), isManualSave);
                return true;
            }
            catch (Exception ex)
            {
                // 디버깅 중단점 방지를 위해 예외를 무시하거나 로그만 남김
                System.Diagnostics.Debug.WriteLine($"ValidateAndSave 오류: {ex.Message}");
                return true;
            }
        }

        private void Save(string missingItems, bool isManualSave = false)
        {
            if (TBName_textBox.Text == "열교없음")
            {
                TBType = null; TBName = null; LinearPoint = null;
                A = 0; B = 0; C = 0; PsiKai = 0; PerArea = 0;
                Calc_dU();
                Calc_Ueff();
            }
            string[][] 프로젝트유형 = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "프로젝트유형번호");
            #region 법규
            String DiIndi_;
            double 법규U = 0;
            String[][] Date = Program.DB.getValue(DB.type.ProjDB, "BuildingGeneral", "법규시기,지역구분", "");
            if (DiIndi == "직접외기" || DiIndi == "간접외기")
            {
                DiIndi_ = DiIndi;
            }
            else if (DiIndi == "통기층")
            {
                DiIndi_ = "직접외기";
            }
            else
            {
                DiIndi_ = "간접외기";
            }
            if (Date.Length > 0)
            {
                String[][] Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "법규열관류율", "열관류율,기준,시기,지역", "구조체 = '외벽' And 시기 = '2018.09' AND  지역 ='" + Date[0][1] + "'  AND 직접간접 =  '" + DiIndi_ + "'");
                if (Value.Length > 0)
                {
                    법규U = Program.UTIL.ToDoubleOrZero(Value[0][0]);
                }
            }
            #endregion
            Program.DB.setValue(DB.type.ProjDB, "ConstructionWall", "번호,프로젝트유형,명칭,Type,기존외벽,덧댐커튼월,U적용방법,직접간접,구조유형,열교유형,열교종류,외장재색,표면열전달저항기준,선형점형," +
                "A,B,C,PsiKai,단위면적당적용," +
                "Rse,Rsi,두께합계,열저항합계,단열재두께," +
                "재료1종류,재료1두께," +
                "재료2종류,재료2두께," +
                "재료3종류,재료3두께," +
                "재료4종류,재료4두께," +
                "재료5종류,재료5두께," +
                "재료6종류,재료6두께," +
                "재료7종류,재료7두께," +
                "재료8종류,재료8두께," +
                "재료9종류,재료9두께," +
                "재료10종류,재료10두께," +
                "흡수율,열관류율,열교가산치,유효열관류율," +
                "법규열관류율,미입력항목",
                "'" + WallNum_textBox.Text + "','" + 프로젝트유형[0][0] + "','" + WallName + "','" + Type + "','" + OldWall + "','" + CWName + "','" + UMethod + "','" + DiIndi + "','" + StructureType + "','" + TBType + "','" + TBName + "','" + Color_Envelope + "','" + ISO_KS + "','" + LinearPoint + "','" +
                A.ToString() + "','" + B.ToString() + "','" + C.ToString() + "','" + PsiKai.ToString() + "','" + PerArea.ToString() + "','" +
                Rse.ToString() + "','" + Rsi.ToString() + "','" + dtot.ToString() + "','" + Rtot.ToString() + "','" + dins.ToString() + "','" +
                Material[0] + "','" + Material_d[0].ToString() + "','" +
                Material[1] + "','" + Material_d[1].ToString() + "','" +
                Material[2] + "','" + Material_d[2].ToString() + "','" +
                Material[3] + "','" + Material_d[3].ToString() + "','" +
                Material[4] + "','" + Material_d[4].ToString() + "','" +
                Material[5] + "','" + Material_d[5].ToString() + "','" +
                Material[6] + "','" + Material_d[6].ToString() + "','" +
                Material[7] + "','" + Material_d[7].ToString() + "','" +
                Material[8] + "','" + Material_d[8].ToString() + "','" +
                Material[9] + "','" + Material_d[9].ToString() + "','" +
                α.ToString() + "','" + Uvalue.ToString() + "','" + dU.ToString() + "','" + Ueff.ToString() + "','" +
                법규U.ToString()
                 + "','" + missingItems + "'", "번호");

        }

        private void reset()
        {
            WallNum_textBox.Text = "";
            Name_textBox.Text = "";

            radioButton1.Checked = false;
            radioButton2.Checked = false;
            radioButton3.Checked = false;
            radioButton4.Checked = false;
            radioButton5.Checked = false;
            radioButton6.Checked = false;

            OldWall_comboBox.SelectedItem = null;
            CW_comboBox.SelectedItem = null;
            Uvalue_comboBox.SelectedItem = null;
            DiIndi_comboBox.SelectedItem = null;

            StructureType_comboBox.SelectedItem = null;

            TBType_textBox.Text = null;
            TBName_textBox.Text = null;
            TBName2_textBox.Text = null;

            Color_comboBox.SelectedItem = null;

            ISO_KS_comboBox.SelectedItem = null;

            PsiKai_textBox.Text = null;
            PerArea_textBox.Text = null;

            PerArea_label1.Text = null;
            PsiKai_label1.Text = null;
            dU_label3.Text = null;

            Rse_textBox.Text = null;
            Rsi_textBox.Text = null;

            Material_dtot_textBox.Text = null;
            Material_Rtot_textBox.Text = null;

            α_textBox.Text = null;
            α2_textBox.Text = null;
            U_textBox.Text = null;

            dU_textBox.Text = null;
            dU2_textBox.Text = "";

            Ueff_textBox.Text = null;
            Ueff2_textBox.Text = null;

            Ucalc_dataGridView.Rows.Clear();

            WallType_pictureBox.Visible = false;
            pictureBox1.Visible = false;
            pictureBox2.Visible = false;
            A = 0;
            B = 0;
            C = 0;
            PsiKai = 0;
            PerArea = 0;
            Rse = 0;
            Rsi = 0;
            for (int i = 0; i < 10; i++)
            {
                Material_d[i] = 0;
                Material_λ[i] = 0;
                Material_R[i] = 0;
            }
            dtot = 0;
            Rtot = 0;
            dins = 0;
            check_dins = 0;
            OldWall_R = 0;
            CW_R = 0;
            α = 0;
            Uvalue = 0;
            dU = 0;
            Ueff = 0;
            SelectRow = 0;

            Old = null;
            WallNum = null;
            WallName = null;
            Type = null;
            check_Type = null;
            OldWall = null;
            CWName = null;
            UMethod = null;
            DiIndi = null;
            StructureType = null;
            check_StructureType = null;
            TBType = null;
            TBName = null;
            Color_Envelope = null;
            ISO_KS = null;
            LinearPoint = null;
        }
        public void LoadData(String ID)            // 리스트에서 항목 더블 클릭시 - 뷰를 ID 의 getValue 값으로 채우기
        {
            reset();


            WallNum_textBox.Text = ID;
            WallNum = ID;


            String[][] Load = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "번호,명칭,Type,기존외벽,덧댐커튼월,U적용방법,직접간접,구조유형,열교유형,열교종류,외장재색,표면열전달저항기준,선형점형," +
             "A,B,C,PsiKai,단위면적당적용," +
             "Rse,Rsi,두께합계,열저항합계,단열재두께," +
             "재료1종류,재료1두께," +
             "재료2종류,재료2두께," +
             "재료3종류,재료3두께," +
             "재료4종류,재료4두께," +
             "재료5종류,재료5두께," +
             "재료6종류,재료6두께," +
             "재료7종류,재료7두께," +
             "재료8종류,재료8두께," +
             "재료9종류,재료9두께," +
             "재료10종류,재료10두께," +
             "흡수율,열관류율,열교가산치,유효열관류율"
                  , "번호 = '" + ID + "'");
            if (Load.Length > 0)
            {
                Name_textBox.Text = Load[0][1];
                Type = Load[0][2];
                switch (Type)
                {
                    case "기존외벽":
                        radioButton1.Checked = true;
                        break;
                    case "신규":
                        radioButton2.Checked = true;
                        break;
                    case "철거 후 신규":
                        radioButton3.Checked = true;
                        break; ;
                    case "외부덧댐":
                        radioButton4.Checked = true;
                        break; ;
                    case "내부덧댐":
                        radioButton5.Checked = true;
                        break; ;
                    case "커튼월덧댐":
                        radioButton6.Checked = true;
                        break; ;
                }
                OldWall = Load[0][3];
                OldWall_comboBox.SelectedIndex = OldWall_comboBox.FindStringExact(OldWall);

                CWName = Load[0][4];
                CW_comboBox.SelectedIndex = CW_comboBox.FindStringExact(CWName);

                UMethod = Load[0][5];
                Uvalue_comboBox.SelectedItem = UMethod;

                DiIndi = Load[0][6];
                DiIndi_comboBox.SelectedItem = DiIndi;
                DiIndi2_comboBox.SelectedItem = DiIndi;

                StructureType = Load[0][7];
                check_StructureType = Load[0][7];
                StructureType_comboBox.SelectedItem = StructureType;

                TBType = Load[0][8];
                TBType_textBox.Text = TBType;

                TBName = Load[0][9];
                if (TBName == "")
                {
                    TBName_textBox.Text = "열교없음";
                }
                else
                {
                    TBName_textBox.Text = TBName;
                    TBName2_textBox.Text = TBName;
                }

                Color_Envelope = Load[0][10];
                Color_comboBox.SelectedItem = Color_Envelope;

                ISO_KS = Load[0][11];
                ISO_KS_comboBox.SelectedItem = ISO_KS;

                LinearPoint = Load[0][12];

                if (LinearPoint == "점형")
                {
                    PerArea_label1.Text = "적용개수";
                    PsiKai_label1.Text = "점형열교 열관류율";
                    dU_label3.Text = "1D 열교가산치";
                }
                else if (LinearPoint == "선형")
                {
                    PerArea_label1.Text = "적용길이";
                    PsiKai_label1.Text = "선형열교 열관류율";
                    dU_label3.Text = "1D 열교가산치";
                }
                else { }

                A = Program.UTIL.ToDoubleOrZero(Load[0][13]);
                B = Program.UTIL.ToDoubleOrZero(Load[0][14]);
                C = Program.UTIL.ToDoubleOrZero(Load[0][15]);

                PsiKai = Program.UTIL.ToDoubleOrZero(Load[0][16]);


                PerArea = Program.UTIL.ToDoubleOrZero(Load[0][17]);

                Rse = Program.UTIL.ToDoubleOrZero(Load[0][18]);
                Rse_textBox.Text = string.Format("{0:F3}", Rse) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";
                Rsi = Program.UTIL.ToDoubleOrZero(Load[0][19]);
                Rsi_textBox.Text = string.Format("{0:F3}", Rsi) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";

                dtot = Program.UTIL.ToDoubleOrZero(Load[0][20]);
                Rtot = Program.UTIL.ToDoubleOrZero(Load[0][21]);
                Material_dtot_textBox.Text = String.Format("{0:F0}", dtot) + " mm";
                Material_Rtot_textBox.Text = String.Format("{0:F2}", Rtot) + " m" + Program.UTIL.Subscript(2, true) + "·K/W";

                dins = Program.UTIL.ToDoubleOrZero(Load[0][22]);
                check_dins = Program.UTIL.ToDoubleOrZero(Load[0][22]);


                α = Program.UTIL.ToDoubleOrZero(Load[0][43]);
                α_textBox.Text = String.Format("{0:F1}", α);
                α2_textBox.Text = String.Format("{0:F1}", α);

                Uvalue = Program.UTIL.ToDoubleOrZero(Load[0][44]);
                U_textBox.Text = string.Format("{0:F3}", Uvalue) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";



                Ucalc_dataGridView.CellValueChanged -= dataGridView1_CellValueChanged;
                try
                {
                    Ucalc_dataGridView.Rows.Clear();
                    for (int i = 0; i < 10; i++)
                    {
                        Material[i] = Load[0][(2 * i + 23)];
                        Material_d[i] = Program.UTIL.ToDoubleOrZero(Load[0][(2 * i + 24)]);
                    }

                    for (int i = 0; i < 10; i++)
                    {
                        if (Material[i] == "공기층")
                        {
                            int nRow = Ucalc_dataGridView.Rows.Add();
                            Ucalc_dataGridView.Rows[i].Cells[5].Value = Material_d[i];
                            Ucalc_dataGridView.Rows[i].Cells[2].Value = Material[i];
                            Ucalc_dataGridView.Rows[i].Cells[3].Value = Material[i];
                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "FFFFFF";
                            Calc_Air_Layer(i, Material_d[i]);
                        }
                        else if (Material[i] != "")
                        {
                            string[][] Value;
                            string[][] OldWall_U;
                            int nRow = Ucalc_dataGridView.Rows.Add();
                            Value = Program.DB.getValue(DB.type.ProjDB, "User_Material", "구분,열전도율", "재료명 = '" + Material[i] + "'");
                            if (Value.Length == 0)
                            {
                                Value = Program.DB.getValue(DB.type.BaseDB_HCneed, "열전도율", "구분,열전도율,색상", "재료명 = '" + Material[i] + "'");
                            }
                            if (Value.Length == 0)
                            {
                                OldWall_U = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "열관류율", "명칭 = '" + Material[i] + "'");
                                if (OldWall_U.Length == 0)
                                {
                                    string[][] CW_U = Program.DB.getValue(DB.type.ProjDB, "ConstructionCW", "패널부분열관류율", "명칭 = '" + Material[i] + "'");
                                    if (CW_U.Length > 0)
                                    {
                                        CW_R = 1 / Program.UTIL.ToDoubleOrZero(CW_U[0][0]);
                                        Ucalc_dataGridView.Rows[nRow].Cells[2].Value = "덧댐커튼월";
                                        Ucalc_dataGridView.Rows[nRow].Cells[3].Value = CWName;
                                        Ucalc_dataGridView.Rows[nRow].Cells[5].Value = 150;
                                        Ucalc_dataGridView.Rows[nRow].Cells[6].Value = string.Format("{0:F2}", CW_R);
                                        Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "97C0D6";
                                    }
                                }
                                else
                                {
                                    OldWall_R = 1 / Program.UTIL.ToDoubleOrZero(OldWall_U[0][0]);
                                    Ucalc_dataGridView.Rows[nRow].Cells[2].Value = "기존외벽";
                                    Ucalc_dataGridView.Rows[nRow].Cells[3].Value = OldWall;
                                    string[][] value = Program.DB.getValue(DB.type.ProjDB, "ConstructionWall", "두께합계", "명칭 ='" + OldWall + "'");
                                    if (value.Length > 0)
                                    {
                                        Ucalc_dataGridView.Rows[nRow].Cells[5].Value = Program.UTIL.ToDoubleOrZero(value[0][0]).ToString("0");
                                    }
                                    Ucalc_dataGridView.Rows[nRow].Cells[6].Value = string.Format("{0:F2}", OldWall_R);
                                    Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                }
                            }
                            else
                            {
                                Material_λ[i] = Program.UTIL.ToDoubleOrZero(Value[0][1]);
                                Material_R[i] = Program.UTIL.ToDoubleOrZero(Load[0][(2 * i + 24)]) / 1000 / Material_λ[i];
                                Ucalc_dataGridView.Rows[nRow].Cells[2].Value = Value[0][0];
                                Ucalc_dataGridView.Rows[nRow].Cells[3].Value = Material[i];
                                Ucalc_dataGridView.Rows[nRow].Cells[4].Value = Value[0][1];
                                Ucalc_dataGridView.Rows[nRow].Cells[5].Value = Load[0][(2 * i + 24)];
                                Ucalc_dataGridView.Rows[nRow].Cells[6].Value = string.Format("{0:F2}", Material_R[i]);
                                try
                                { Ucalc_dataGridView.Rows[nRow].Cells[7].Value = Value[0][2]; }
                                catch { }
                            }


                            if (Ucalc_dataGridView.Rows[nRow].Cells[2].Value != null)
                            {
                                if (Ucalc_dataGridView.Rows[nRow].Cells[7].Value == null)
                                {
                                    switch (Ucalc_dataGridView.Rows[nRow].Cells[2].Value.ToString())
                                    {
                                        case "기존외벽":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                            break;
                                        case "기존지붕":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                            break;
                                        case "기존바닥":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "6e6e6e";
                                            break; ;
                                        case "덧댐커튼월":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "99CCFF";
                                            break; ;
                                        case "공기층":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "FFFFFF";
                                            break; ;
                                        case "단열재":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "FAEB78";
                                            break; ;
                                        case "시멘트모르타르/콘크리트":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "b4b4b4";
                                            break; ;
                                        case "벽돌/타일":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "D2691E";
                                            break; ;
                                        case "석재":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "A98B59";
                                            break; ;
                                        case "보드":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "497649";
                                            break; ;
                                        case "목재":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "A06641";
                                            break; ;
                                        case "바닥재":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "828282";
                                            break; ;
                                        case "방습재료":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "a0a0a0";
                                            break; ;
                                        case "벽지":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "497649";
                                            break; ;
                                        case "금속계":
                                            Ucalc_dataGridView.Rows[nRow].Cells[7].Value = "C8D7FF";
                                            break; ;
                                    }
                                }
                            }
                        }
                        else { }
                    }

                    Load_Material_Num();

                }
                finally
                {
                    Ucalc_dataGridView.CellValueChanged += dataGridView1_CellValueChanged;
                }
                dU = Program.UTIL.ToDoubleOrZero(Load[0][45]);
                dU_textBox.Text = string.Format("{0:F3}", dU) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";

                if (PerArea != 0)
                {
                    PerArea_textBox.Text = string.Format("{0:F3}", Program.UTIL.ToDoubleOrZero(Load[0][17])) + (LinearPoint == "점형" ? " EA/m" : " m/m") + Program.UTIL.Subscript(2, true);
                }
                if (PerArea_textBox.Text != "" && PerArea != 0)
                {
                    PsiKai_textBox.Text = string.Format("{0:F3}", Program.UTIL.ToDoubleOrZero(Load[0][16])) + (LinearPoint == "점형" ? " W/K" : " W/mK");
                    dU2_textBox.Text = string.Format("{0:F3}", Program.UTIL.ToDoubleOrZero(Load[0][45])) + " W/m" + Program.UTIL.Subscript(2, true) + "·K";
                }

                Ueff = Program.UTIL.ToDoubleOrZero(Load[0][46]);
                Ueff_textBox.Text = string.Format("{0:F3}", Ueff) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";
                Ueff2_textBox.Text = string.Format("{0:F3}", Ueff) + " W/(m" + Program.UTIL.Subscript(2, true) + "∙K)";

                string[][] Image = Program.DB.getValue(DB.type.BaseDB_HCneed, "메뉴아이콘", "하위메뉴아이콘", "하위메뉴명 = '외벽'");
                Icon_pictureBox.Load(Program.gPath + Image[0][0]);
                Icon_pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                if (UMethod == "계산")
                {
                    Calc_U();
                    Calc_Ueff();
                }
                else if (UMethod == "진단")
                {
                    U_textBox_TextChanged(U_textBox, EventArgs.Empty);
                }
                Load_WallType_image(Type);
                Load_TB_Image();

            }
        }

        public void ResetForm(String ID) // 리스트에서 추가 버튼 클릭시 - 뷰 초기화
        {
            WallNum_textBox.Text = ID;
            WallNum = ID;
        }

        private void info_Click(object sender, EventArgs e)
        {
            string basePath = Program.gPath + "Manual\\1.contents\\3.Wall";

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

        private void Ucalc_tabPage_Click(object sender, EventArgs e)
        {

        }
    }
}
