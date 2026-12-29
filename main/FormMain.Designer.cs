namespace main
{
    partial class FormMain
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMain));
            splitContainer1 = new SplitContainer();
            toolStripContainer1 = new ToolStripContainer();
            toolStrip1 = new ToolStrip();
            New = new ToolStripButton();
            toolStripSeparator2 = new ToolStripSeparator();
            ProjectOpen = new ToolStripButton();
            toolStripSeparator1 = new ToolStripSeparator();
            SaveButton = new ToolStripButton();
            toolStripSeparator6 = new ToolStripSeparator();
            EnergyNeed_Sim = new ToolStripButton();
            toolStripSeparator3 = new ToolStripSeparator();
            AHUNeed_Sim = new ToolStripButton();
            toolStripSeparator5 = new ToolStripSeparator();
            FinalEnergy_Sim = new ToolStripButton();
            toolStripSeparator4 = new ToolStripSeparator();
            Element_Sim = new ToolStripButton();
            toolStripSeparator7 = new ToolStripSeparator();
            PrintButton = new ToolStripButton();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.SuspendLayout();
            toolStripContainer1.ContentPanel.SuspendLayout();
            toolStripContainer1.TopToolStripPanel.SuspendLayout();
            toolStripContainer1.SuspendLayout();
            toolStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.FixedPanel = FixedPanel.Panel1;
            splitContainer1.IsSplitterFixed = true;
            splitContainer1.Location = new Point(0, 0);
            splitContainer1.Name = "splitContainer1";
            splitContainer1.Panel1MinSize = 200;
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.AutoScroll = true;
            splitContainer1.Size = new Size(1664, 691);
            splitContainer1.SplitterDistance = 360;
            splitContainer1.TabIndex = 0;
            splitContainer1.Resize += OnResize;
            // 
            // toolStripContainer1
            // 
            toolStripContainer1.BottomToolStripPanelVisible = false;
            // 
            // toolStripContainer1.ContentPanel
            // 
            toolStripContainer1.ContentPanel.Controls.Add(splitContainer1);
            toolStripContainer1.ContentPanel.Size = new Size(1664, 691);
            toolStripContainer1.Dock = DockStyle.Fill;
            toolStripContainer1.LeftToolStripPanelVisible = false;
            toolStripContainer1.Location = new Point(0, 0);
            toolStripContainer1.Name = "toolStripContainer1";
            toolStripContainer1.RightToolStripPanelVisible = false;
            toolStripContainer1.Size = new Size(1664, 771);
            toolStripContainer1.TabIndex = 0;
            toolStripContainer1.Text = "toolStripContainer1";
            // 
            // toolStripContainer1.TopToolStripPanel
            // 
            toolStripContainer1.TopToolStripPanel.BackColor = Color.FromArgb(39, 97, 143);
            toolStripContainer1.TopToolStripPanel.Controls.Add(toolStrip1);
            toolStripContainer1.TopToolStripPanel.MinimumSize = new Size(0, 32);
            // 
            // toolStrip1
            // 
            toolStrip1.BackColor = Color.Transparent;
            toolStrip1.ForeColor = Color.FromArgb(218, 229, 239);
            toolStrip1.Dock = DockStyle.None;
            toolStrip1.ImageScalingSize = new Size(35, 35);
            toolStrip1.Items.AddRange(new ToolStripItem[] { New, toolStripSeparator2, ProjectOpen, toolStripSeparator1, SaveButton, toolStripSeparator6, EnergyNeed_Sim, toolStripSeparator3, AHUNeed_Sim, toolStripSeparator5, FinalEnergy_Sim, toolStripSeparator4, Element_Sim, toolStripSeparator7, PrintButton });
            toolStrip1.Location = new Point(3, 0);
            toolStrip1.Name = "toolStrip1";
            toolStrip1.Size = new Size(663, 80);
            toolStrip1.TabIndex = 0;
            // 
            // New
            // 
            New.AutoSize = false;
            New.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            New.Image = (Image)resources.GetObject("New.Image");
            New.ImageTransparentColor = Color.Magenta;
            New.Margin = new Padding(2);
            New.Name = "New";
            New.Padding = new Padding(6);
            New.Size = new Size(72, 76);
            New.Text = "신규";
            New.TextImageRelation = TextImageRelation.ImageAboveText;
            New.ToolTipText = "새 프로젝트";
            New.Click += toolStripButton1_Click;
            // 
            // toolStripSeparator2
            // 
            toolStripSeparator2.Name = "toolStripSeparator2";
            toolStripSeparator2.Size = new Size(6, 80);
            // 
            // ProjectOpen
            // 
            ProjectOpen.AutoSize = false;
            ProjectOpen.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            ProjectOpen.Image = (Image)resources.GetObject("ProjectOpen.Image");
            ProjectOpen.ImageTransparentColor = Color.Magenta;
            ProjectOpen.Margin = new Padding(2);
            ProjectOpen.Name = "ProjectOpen";
            ProjectOpen.Padding = new Padding(6);
            ProjectOpen.Size = new Size(72, 76);
            ProjectOpen.Text = "열기";
            ProjectOpen.TextImageRelation = TextImageRelation.ImageAboveText;
            ProjectOpen.ToolTipText = "프로젝트 열기";
            ProjectOpen.Click += ProjectOpen_Click;
            // 
            // toolStripSeparator1
            // 
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new Size(6, 80);
            // 
            // SaveButton
            // 
            SaveButton.AutoSize = false;
            SaveButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            SaveButton.Image = (Image)resources.GetObject("SaveButton.Image");
            SaveButton.ImageTransparentColor = Color.Magenta;
            SaveButton.Margin = new Padding(2);
            SaveButton.Name = "SaveButton";
            SaveButton.Padding = new Padding(6);
            SaveButton.Size = new Size(72, 76);
            SaveButton.Text = "저장";
            SaveButton.TextImageRelation = TextImageRelation.ImageAboveText;
            SaveButton.ToolTipText = "프로젝트 저장";
            SaveButton.Click += SaveButton_Click;
            // 
            // toolStripSeparator6
            // 
            toolStripSeparator6.Name = "toolStripSeparator6";
            toolStripSeparator6.Size = new Size(6, 80);
            // 
            // EnergyNeed_Sim
            // 
            EnergyNeed_Sim.AutoSize = false;
            EnergyNeed_Sim.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            EnergyNeed_Sim.Image = (Image)resources.GetObject("EnergyNeed_Sim.Image");
            EnergyNeed_Sim.ImageTransparentColor = Color.Magenta;
            EnergyNeed_Sim.Margin = new Padding(2);
            EnergyNeed_Sim.Name = "EnergyNeed_Sim";
            EnergyNeed_Sim.Padding = new Padding(6);
            EnergyNeed_Sim.Size = new Size(72, 76);
            EnergyNeed_Sim.Text = "요구량";
            EnergyNeed_Sim.TextImageRelation = TextImageRelation.ImageAboveText;
            EnergyNeed_Sim.ToolTipText = "에너지요구량 계산";
            EnergyNeed_Sim.Click += EnergyNeed_Sim_Click;
            // 
            // toolStripSeparator3
            // 
            toolStripSeparator3.Name = "toolStripSeparator3";
            toolStripSeparator3.Size = new Size(6, 80);
            // 
            // AHUNeed_Sim
            // 
            AHUNeed_Sim.AutoSize = false;
            AHUNeed_Sim.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            AHUNeed_Sim.Image = (Image)resources.GetObject("AHUNeed_Sim.Image");
            AHUNeed_Sim.ImageTransparentColor = Color.Magenta;
            AHUNeed_Sim.Margin = new Padding(2);
            AHUNeed_Sim.Name = "AHUNeed_Sim";
            AHUNeed_Sim.Padding = new Padding(6);
            AHUNeed_Sim.Size = new Size(72, 76);
            AHUNeed_Sim.Text = "공조";
            AHUNeed_Sim.TextImageRelation = TextImageRelation.ImageAboveText;
            AHUNeed_Sim.ToolTipText = "공조 계산";
            AHUNeed_Sim.Click += AHUNeed_Sim_Click;
            // 
            // toolStripSeparator5
            // 
            toolStripSeparator5.Name = "toolStripSeparator5";
            toolStripSeparator5.Size = new Size(6, 80);
            // 
            // FinalEnergy_Sim
            // 
            FinalEnergy_Sim.AutoSize = false;
            FinalEnergy_Sim.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            FinalEnergy_Sim.Image = (Image)resources.GetObject("FinalEnergy_Sim.Image");
            FinalEnergy_Sim.ImageTransparentColor = Color.Magenta;
            FinalEnergy_Sim.Margin = new Padding(2);
            FinalEnergy_Sim.Name = "FinalEnergy_Sim";
            FinalEnergy_Sim.Padding = new Padding(6);
            FinalEnergy_Sim.Size = new Size(72, 76);
            FinalEnergy_Sim.Text = "소요량";
            FinalEnergy_Sim.TextImageRelation = TextImageRelation.ImageAboveText;
            FinalEnergy_Sim.ToolTipText = "에너지소요량 계산";
            FinalEnergy_Sim.Click += FinalEnergy_Sim_Click;
            // 
            // toolStripSeparator4
            // 
            toolStripSeparator4.Name = "toolStripSeparator4";
            toolStripSeparator4.Size = new Size(6, 80);
            // 
            // Element_Sim
            // 
            Element_Sim.AutoSize = false;
            Element_Sim.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            Element_Sim.Image = (Image)resources.GetObject("Element_Sim.Image");
            Element_Sim.ImageTransparentColor = Color.Magenta;
            Element_Sim.Margin = new Padding(2);
            Element_Sim.Name = "Element_Sim";
            Element_Sim.Padding = new Padding(6);
            Element_Sim.Size = new Size(72, 76);
            Element_Sim.Text = "요소기술";
            Element_Sim.TextImageRelation = TextImageRelation.ImageAboveText;
            Element_Sim.ToolTipText = "요소기술 계산";
            Element_Sim.Click += Element_Sim_Click;
            // 
            // toolStripSeparator7
            //
            toolStripSeparator7.Name = "toolStripSeparator7";
            toolStripSeparator7.Size = new Size(6, 80);
            //
            // PrintButton
            //
            PrintButton.AutoSize = false;
            PrintButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            PrintButton.Image = (Image)resources.GetObject("PrintButton.Image");
            PrintButton.ImageTransparentColor = Color.Magenta;
            PrintButton.Margin = new Padding(2);
            PrintButton.Name = "PrintButton";
            PrintButton.Padding = new Padding(6);
            PrintButton.Size = new Size(72, 76);
            PrintButton.Text = "인쇄";
            PrintButton.TextImageRelation = TextImageRelation.ImageAboveText;
            PrintButton.ToolTipText = "레포트 일괄 인쇄";
            PrintButton.Click += PrintButton_Click;
            //
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1664, 771);
            Controls.Add(toolStripContainer1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "FormMain";
            Text = "ZEROFIX";
            FormClosed += OnClosed;
            Load += FormMain_Load;
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            toolStripContainer1.ContentPanel.ResumeLayout(false);
            toolStripContainer1.TopToolStripPanel.ResumeLayout(false);
            toolStripContainer1.TopToolStripPanel.PerformLayout();
            toolStripContainer1.ResumeLayout(false);
            toolStripContainer1.PerformLayout();
            toolStrip1.ResumeLayout(false);
            toolStrip1.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        public SplitContainer splitContainer1;
        private ToolStripContainer toolStripContainer1;
        private ToolStrip toolStrip1;
        private ToolStripButton New;
        private ToolStripButton ProjectOpen;
        private ToolStripButton EnergyNeed_Sim;
        private ToolStripButton FinalEnergy_Sim;
        private ToolStripButton Element_Sim;
        private ToolStripSeparator toolStripSeparator2;
        private ToolStripSeparator toolStripSeparator1;
        private ToolStripSeparator toolStripSeparator3;
        private ToolStripSeparator toolStripSeparator4;
        private ToolStripButton toolStripButton1;
        private ToolStripButton AHUNeed_Sim;
        private ToolStripSeparator toolStripSeparator5;
        private ToolStripButton SaveButton;
        private ToolStripSeparator toolStripSeparator6;
        private ToolStripSeparator toolStripSeparator7;
        private ToolStripButton PrintButton;
    }
}