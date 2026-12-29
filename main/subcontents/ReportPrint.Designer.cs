namespace main.subcontents
{
    partial class ReportPrint
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
            GeneralPanel = new Panel();
            label4 = new Label();
            Icon_pictureBox = new PictureBox();
            ReportPrint_dataGridView = new DataGridView();
            Print_button = new Button();
            Close_button = new Button();
            Preview_label = new Label();
            webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
            ((System.ComponentModel.ISupportInitialize)ReportPrint_dataGridView).BeginInit();
            ((System.ComponentModel.ISupportInitialize)webView21).BeginInit();
            GeneralPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)Icon_pictureBox).BeginInit();
            SuspendLayout();
            //
            // GeneralPanel
            //
            GeneralPanel.BackColor = Color.AliceBlue;
            GeneralPanel.Controls.Add(label4);
            GeneralPanel.Controls.Add(Icon_pictureBox);
            GeneralPanel.Location = new Point(0, -2);
            GeneralPanel.Name = "GeneralPanel";
            GeneralPanel.Size = new Size(600, 74);
            GeneralPanel.TabIndex = 18;
            //
            // label4
            //
            label4.AutoSize = true;
            label4.Font = new Font("나눔바른고딕", 9.75F, FontStyle.Bold);
            label4.Location = new Point(68, 32);
            label4.Name = "label4";
            label4.Size = new Size(55, 15);
            label4.TabIndex = 103;
            label4.Text = "레포트 일괄 인쇄";
            //
            // Icon_pictureBox
            //
            Icon_pictureBox.Location = new Point(12, 14);
            Icon_pictureBox.Name = "Icon_pictureBox";
            Icon_pictureBox.Size = new Size(50, 50);
            Icon_pictureBox.TabIndex = 102;
            Icon_pictureBox.TabStop = false;
            //
            // ReportPrint_dataGridView
            //
            ReportPrint_dataGridView.AllowUserToAddRows = false;
            ReportPrint_dataGridView.AllowUserToDeleteRows = false;
            ReportPrint_dataGridView.AllowUserToResizeColumns = false;
            ReportPrint_dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            ReportPrint_dataGridView.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            ReportPrint_dataGridView.BackgroundColor = SystemColors.Control;
            ReportPrint_dataGridView.BorderStyle = BorderStyle.None;
            ReportPrint_dataGridView.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            ReportPrint_dataGridView.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle1.BackColor = SystemColors.GradientActiveCaption;
            dataGridViewCellStyle1.Font = new Font("나눔바른고딕", 9.75F);
            dataGridViewCellStyle1.ForeColor = SystemColors.WindowText;
            dataGridViewCellStyle1.SelectionBackColor = SystemColors.GradientActiveCaption;
            dataGridViewCellStyle1.SelectionForeColor = Color.Black;
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
            ReportPrint_dataGridView.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            ReportPrint_dataGridView.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            ReportPrint_dataGridView.Location = new Point(0, 74);
            ReportPrint_dataGridView.Name = "ReportPrint_dataGridView";
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle2.BackColor = SystemColors.Control;
            dataGridViewCellStyle2.Font = new Font("나눔바른고딕", 9.75F);
            dataGridViewCellStyle2.ForeColor = SystemColors.WindowText;
            dataGridViewCellStyle2.SelectionBackColor = SystemColors.Control;
            dataGridViewCellStyle2.SelectionForeColor = SystemColors.HighlightText;
            dataGridViewCellStyle2.WrapMode = DataGridViewTriState.True;
            ReportPrint_dataGridView.RowHeadersDefaultCellStyle = dataGridViewCellStyle2;
            ReportPrint_dataGridView.RowHeadersVisible = false;
            ReportPrint_dataGridView.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle3.Font = new Font("나눔바른고딕", 9.75F);
            dataGridViewCellStyle3.ForeColor = Color.Black;
            dataGridViewCellStyle3.SelectionBackColor = SystemColors.GradientInactiveCaption;
            dataGridViewCellStyle3.SelectionForeColor = Color.Black;
            ReportPrint_dataGridView.RowsDefaultCellStyle = dataGridViewCellStyle3;
            ReportPrint_dataGridView.Size = new Size(600, 518);
            ReportPrint_dataGridView.TabIndex = 19;
            ReportPrint_dataGridView.EditMode = DataGridViewEditMode.EditProgrammatically;
            ReportPrint_dataGridView.CellClick += ReportPrint_dataGridView_CellClick;
            //
            // webView21
            //
            webView21.Location = new Point(608, 0);
            webView21.Name = "webView21";
            webView21.Size = new Size(466, 642);
            webView21.Visible = false;
            webView21.ZoomFactor = 1D;
            //
            // Preview_label
            //
            Preview_label.BackColor = SystemColors.InactiveBorder;
            Preview_label.ForeColor = SystemColors.GrayText;
            Preview_label.Location = new Point(608, 0);
            Preview_label.Name = "Preview_label";
            Preview_label.Size = new Size(466, 642);
            Preview_label.TextAlign = ContentAlignment.MiddleCenter;
            //
            // Print_button
            //
            Print_button.BackColor = SystemColors.ButtonHighlight;
            Print_button.Enabled = false;
            Print_button.ForeColor = Color.Black;
            Print_button.Location = new Point(309, 604);
            Print_button.Name = "Print_button";
            Print_button.Size = new Size(135, 25);
            Print_button.TabIndex = 23;
            Print_button.Text = "인쇄";
            Print_button.UseVisualStyleBackColor = true;
            Print_button.Click += Print_button_Click;
            //
            // Close_button
            //
            Close_button.BackColor = SystemColors.ButtonHighlight;
            Close_button.ForeColor = Color.Black;
            Close_button.Location = new Point(450, 604);
            Close_button.Name = "Close_button";
            Close_button.Size = new Size(135, 25);
            Close_button.TabIndex = 24;
            Close_button.Text = "닫기";
            Close_button.UseVisualStyleBackColor = true;
            Close_button.DialogResult = DialogResult.Cancel;
            // ReportPrint
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.Control;
            CancelButton = Close_button;
            ClientSize = new Size(1074, 642);
            Controls.Add(ReportPrint_dataGridView);
            Controls.Add(Print_button);
            Controls.Add(Close_button);
            Controls.Add(GeneralPanel);
            Controls.Add(webView21);
            Controls.Add(Preview_label);
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            Name = "ReportPrint";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "레포트 일괄 인쇄";
            ((System.ComponentModel.ISupportInitialize)ReportPrint_dataGridView).EndInit();
            ((System.ComponentModel.ISupportInitialize)webView21).EndInit();
            GeneralPanel.ResumeLayout(false);
            GeneralPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)Icon_pictureBox).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel GeneralPanel;
        private Label label4;
        private PictureBox Icon_pictureBox;
        private DataGridView ReportPrint_dataGridView;
        private Button Print_button;
        private Button Close_button;
        private Label Preview_label;
        private Microsoft.Web.WebView2.WinForms.WebView2 webView21;
    }
}
