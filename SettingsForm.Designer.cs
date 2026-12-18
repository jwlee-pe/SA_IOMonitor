namespace IOMonitor
{
	partial class SettingsForm
	{
		/// <summary>
		/// 필수 디자이너 변수입니다.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// 사용 중인 모든 리소스를 정리합니다.
		/// </summary>
		/// <param name="disposing">관리되는 리소스를 삭제해야 하면 true이고, 그렇지 않으면 false입니다.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form 디자이너에서 생성한 코드

		/// <summary>
		/// 디자이너 지원에 필요한 메서드입니다.
		/// 이 메서드의 내용을 코드 편집기로 수정하지 마세요.
		/// </summary>
		private void InitializeComponent()
		{
      this.grpMode = new System.Windows.Forms.GroupBox();
      this.rbTcp = new System.Windows.Forms.RadioButton();
      this.rbUdp = new System.Windows.Forms.RadioButton();
      this.grpModules = new System.Windows.Forms.GroupBox();
      this.lblModHint = new System.Windows.Forms.Label();
      this.gridModules = new System.Windows.Forms.DataGridView();
      this.colUse = new System.Windows.Forms.DataGridViewCheckBoxColumn();
      this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
      this.colDump = new System.Windows.Forms.DataGridViewTextBoxColumn();
      this.btnOk = new System.Windows.Forms.Button();
      this.btnCancel = new System.Windows.Forms.Button();
      this.grpMode.SuspendLayout();
      this.grpModules.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)(this.gridModules)).BeginInit();
      this.SuspendLayout();
      //
      // grpMode
      //
      this.grpMode.Controls.Add(this.rbTcp);
      this.grpMode.Controls.Add(this.rbUdp);
      this.grpMode.Location = new System.Drawing.Point(12, 12);
      this.grpMode.Name = "grpMode";
      this.grpMode.Size = new System.Drawing.Size(400, 84);
      this.grpMode.TabIndex = 0;
      this.grpMode.TabStop = false;
      this.grpMode.Text = "통신 방식";
      //
      // rbTcp
      //
      this.rbTcp.AutoSize = true;
      this.rbTcp.Location = new System.Drawing.Point(16, 52);
      this.rbTcp.Name = "rbTcp";
      this.rbTcp.Size = new System.Drawing.Size(260, 19);
      this.rbTcp.TabIndex = 1;
      this.rbTcp.Text = "TCP  (LAN A, PC IP 192.168.100.250)";
      this.rbTcp.UseVisualStyleBackColor = true;
      this.rbTcp.CheckedChanged += new System.EventHandler(this.rbMode_CheckedChanged);
      //
      // rbUdp
      //
      this.rbUdp.AutoSize = true;
      this.rbUdp.Checked = true;
      this.rbUdp.Location = new System.Drawing.Point(16, 26);
      this.rbUdp.Name = "rbUdp";
      this.rbUdp.Size = new System.Drawing.Size(220, 19);
      this.rbUdp.TabIndex = 0;
      this.rbUdp.TabStop = true;
      this.rbUdp.Text = "UDP  (PC IP 192.168.100.10)";
      this.rbUdp.UseVisualStyleBackColor = true;
      this.rbUdp.CheckedChanged += new System.EventHandler(this.rbMode_CheckedChanged);
      //
      // grpModules
      //
      this.grpModules.Controls.Add(this.lblModHint);
      this.grpModules.Controls.Add(this.gridModules);
      this.grpModules.Location = new System.Drawing.Point(12, 104);
      this.grpModules.Name = "grpModules";
      this.grpModules.Size = new System.Drawing.Size(400, 260);
      this.grpModules.TabIndex = 1;
      this.grpModules.TabStop = false;
      this.grpModules.Text = "TCP 접속 모듈";
      //
      // lblModHint
      //
      this.lblModHint.AutoSize = true;
      this.lblModHint.Location = new System.Drawing.Point(10, 232);
      this.lblModHint.Name = "lblModHint";
      this.lblModHint.Size = new System.Drawing.Size(330, 15);
      this.lblModHint.TabIndex = 1;
      this.lblModHint.Text = "모듈 ID 1~19, 덤프 주기 100~30000ms (행 삭제: Delete 키)";
      //
      // gridModules
      //
      this.gridModules.AllowUserToResizeRows = false;
      this.gridModules.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
      this.gridModules.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colUse,
            this.colId,
            this.colDump});
      this.gridModules.Location = new System.Drawing.Point(10, 24);
      this.gridModules.MultiSelect = false;
      this.gridModules.Name = "gridModules";
      this.gridModules.RowHeadersWidth = 30;
      this.gridModules.RowTemplate.Height = 23;
      this.gridModules.Size = new System.Drawing.Size(380, 200);
      this.gridModules.TabIndex = 0;
      this.gridModules.DefaultValuesNeeded += new System.Windows.Forms.DataGridViewRowEventHandler(this.gridModules_DefaultValuesNeeded);
      //
      // colUse
      //
      this.colUse.HeaderText = "사용";
      this.colUse.Name = "colUse";
      this.colUse.Width = 60;
      //
      // colId
      //
      this.colId.HeaderText = "모듈 ID";
      this.colId.Name = "colId";
      this.colId.Width = 120;
      //
      // colDump
      //
      this.colDump.HeaderText = "덤프 주기(ms)";
      this.colDump.Name = "colDump";
      this.colDump.Width = 150;
      //
      // btnOk
      //
      this.btnOk.Location = new System.Drawing.Point(236, 376);
      this.btnOk.Name = "btnOk";
      this.btnOk.Size = new System.Drawing.Size(84, 30);
      this.btnOk.TabIndex = 2;
      this.btnOk.Text = "저장";
      this.btnOk.UseVisualStyleBackColor = true;
      this.btnOk.Click += new System.EventHandler(this.btnOk_Click);
      //
      // btnCancel
      //
      this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
      this.btnCancel.Location = new System.Drawing.Point(328, 376);
      this.btnCancel.Name = "btnCancel";
      this.btnCancel.Size = new System.Drawing.Size(84, 30);
      this.btnCancel.TabIndex = 3;
      this.btnCancel.Text = "취소";
      this.btnCancel.UseVisualStyleBackColor = true;
      //
      // SettingsForm
      //
      this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
      this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
      this.CancelButton = this.btnCancel;
      this.ClientSize = new System.Drawing.Size(424, 418);
      this.Controls.Add(this.btnCancel);
      this.Controls.Add(this.btnOk);
      this.Controls.Add(this.grpModules);
      this.Controls.Add(this.grpMode);
      this.Font = new System.Drawing.Font("맑은 고딕", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
      this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
      this.MaximizeBox = false;
      this.MinimizeBox = false;
      this.Name = "SettingsForm";
      this.ShowInTaskbar = false;
      this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
      this.Text = "설정";
      this.grpMode.ResumeLayout(false);
      this.grpMode.PerformLayout();
      this.grpModules.ResumeLayout(false);
      this.grpModules.PerformLayout();
      ((System.ComponentModel.ISupportInitialize)(this.gridModules)).EndInit();
      this.ResumeLayout(false);

		}

		#endregion

    private System.Windows.Forms.GroupBox grpMode;
    private System.Windows.Forms.RadioButton rbTcp;
    private System.Windows.Forms.RadioButton rbUdp;
    private System.Windows.Forms.GroupBox grpModules;
    private System.Windows.Forms.Label lblModHint;
    private System.Windows.Forms.DataGridView gridModules;
    private System.Windows.Forms.DataGridViewCheckBoxColumn colUse;
    private System.Windows.Forms.DataGridViewTextBoxColumn colId;
    private System.Windows.Forms.DataGridViewTextBoxColumn colDump;
    private System.Windows.Forms.Button btnOk;
    private System.Windows.Forms.Button btnCancel;
  }
}
