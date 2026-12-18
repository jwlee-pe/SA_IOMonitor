using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace IOMonitor
{
	// 설정 다이얼로그 : 통신 방식(UDP/TCP), TCP 접속 모듈 목록
	// readOnly = true 이면 보기만 (통신 시작 후)
	public partial class SettingsForm : Form
	{
		private readonly bool readOnly;

		// [저장]으로 닫힌 경우의 결과
		public NetConfig Result { get; private set; }

		public SettingsForm(NetConfig cfg, bool readOnly)
		{
			InitializeComponent();
			this.readOnly = readOnly;

			rbTcp.Checked = cfg.IsTcp;
			rbUdp.Checked = !cfg.IsTcp;
			foreach (var m in cfg.Modules)
				gridModules.Rows.Add(m.Use, m.Id.ToString(), m.DumpMs.ToString());

			if (readOnly)
			{
				Text = "설정 (통신 중 - 보기만)";
				grpMode.Enabled = false;
				gridModules.ReadOnly = true;
				gridModules.AllowUserToAddRows = false;
				gridModules.AllowUserToDeleteRows = false;
				btnOk.Visible = false;
				btnCancel.Text = "닫기";
			}
			UpdateModuleEnable();
		}

		private void UpdateModuleEnable()
		{
			// UDP는 기존 방식 그대로 동작하므로 모듈 목록을 쓰지 않는다
			grpModules.Enabled = rbTcp.Checked;
		}

		private void rbMode_CheckedChanged(object sender, EventArgs e)
		{
			UpdateModuleEnable();
		}

		private void gridModules_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
		{
			e.Row.Cells[colUse.Index].Value = true;
			e.Row.Cells[colDump.Index].Value = NetModule.DefaultDumpMs.ToString();
		}

		private bool Fail(DataGridViewRow row, int col, string msg)
		{
			gridModules.CurrentCell = row.Cells[col];
			MessageBox.Show(this, msg, "설정", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return false;
		}

		private bool BuildResult(out NetConfig cfg)
		{
			cfg = new NetConfig { Mode = rbTcp.Checked ? NetConfig.ModeTcp : NetConfig.ModeUdp };
			gridModules.EndEdit();

			foreach (DataGridViewRow row in gridModules.Rows)
			{
				if (row.IsNewRow) continue;
				string sId = Convert.ToString(row.Cells[colId.Index].Value).Trim();
				string sDump = Convert.ToString(row.Cells[colDump.Index].Value).Trim();
				if (sId == "" && sDump == "") continue;    // 빈 행은 무시

				int id, ms;
				if (!int.TryParse(sId, out id) || id < NetModule.MinId || id > NetModule.MaxId)
					return Fail(row, colId.Index, String.Format("모듈 ID는 {0}~{1} 사이의 숫자로 입력하세요.", NetModule.MinId, NetModule.MaxId));
				if (cfg.Modules.Any(m => m.Id == id))
					return Fail(row, colId.Index, String.Format("모듈 ID {0}이(가) 중복되었습니다.", id));
				if (!int.TryParse(sDump, out ms) || ms < NetModule.MinDumpMs || ms > NetModule.MaxDumpMs)
					return Fail(row, colDump.Index, String.Format("덤프 주기는 {0}~{1}ms 사이로 입력하세요.", NetModule.MinDumpMs, NetModule.MaxDumpMs));

				bool use = row.Cells[colUse.Index].Value is bool && (bool)row.Cells[colUse.Index].Value;
				cfg.Modules.Add(new NetModule { Id = id, DumpMs = ms, Use = use });
			}

			if (cfg.IsTcp && !cfg.Modules.Any(m => m.Use))
			{
				MessageBox.Show(this, "TCP는 사용할 모듈을 하나 이상 선택하세요.", "설정", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return false;
			}
			if (cfg.Modules.Count == 0)
				cfg.Modules.Add(new NetModule());
			return true;
		}

		private void btnOk_Click(object sender, EventArgs e)
		{
			if (readOnly) return;
			NetConfig cfg;
			if (!BuildResult(out cfg)) return;
			Result = cfg;
			DialogResult = DialogResult.OK;
			Close();
		}
	}
}
