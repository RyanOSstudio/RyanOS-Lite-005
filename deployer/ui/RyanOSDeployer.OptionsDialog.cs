using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSDeployer;

/// <summary>
/// 部署选项窗口（V4 Flow Deck）：620×720 固定，顶部标题 + 右上圆形 ×，
/// 滚动区 group 玻璃卡（圆角 22），行使用 V4 switch / radio-pill 样式；
/// 分组、名称、默认值、依赖、单选与否全部来自 .ryan 解析结果（不写死）。
/// 业务逻辑保持：ValidateRequired() / Collect() / RefreshDependencies()。
/// </summary>
public class OptionsDialog : Form
{
	private static readonly Color Bg = Color.FromArgb(5, 9, 18);

	public List<string> Selected = new List<string>();

	private readonly List<FeaturePageModel> _pages;

	private readonly Dictionary<string, ToggleBox> _checks = new Dictionary<string, ToggleBox>();

	private readonly List<Tuple<FeaturePageModel, Panel>> _blocks = new List<Tuple<FeaturePageModel, Panel>>();

	private Point _dragPoint;

	private bool _dragging;

	public OptionsDialog(List<FeaturePageModel> pages, string title)
	{
		_pages = pages;
		Text = title + " 选项";
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.CenterParent;
		BackColor = Bg;
		DoubleBuffered = true;
		// DPI：620×720 逻辑 → 物理；AutoScaleMode.None；字体同步放大
		float k = UiTheme.GetScale(this);
		UiTheme.K = k;
		AutoScaleMode = AutoScaleMode.None;
		Font = UiTheme.Reg(9f * k);
		base.ClientSize = new Size(UiTheme.Sc(620), UiTheme.Sc(720));
		int S(float v)
		{
			return UiTheme.Sc(v);
		}

		// 顶部标题 + 说明
		Label label = new Label
		{
			Text = "选择部署选项",
			ForeColor = UiTheme.TextMain,
			BackColor = Color.Transparent,
			Font = UiTheme.Semi(15f * k),       // 20px
			AutoSize = false,
			Size = new Size(S(500), S(34)),
			TextAlign = ContentAlignment.MiddleLeft,
			Location = new Point(S(30), S(24))
		};
		base.Controls.Add(label);
		Label value = new Label
		{
			Text = "这些选项由 .ryan 包内剧本配置动态生成，将直接传给部署引擎。",
			ForeColor = UiTheme.TextDim,
			BackColor = Color.Transparent,
			Font = UiTheme.Reg(8.25f * k),      // 11px
			AutoSize = false,
			Size = new Size(S(540), S(22)),
			Location = new Point(S(30), S(55))
		};
		base.Controls.Add(value);

		// 滚动区（24,88）→（596,644），底部按钮固定在 656
		BackdropPanel backdropPanel = new BackdropPanel
		{
			Location = new Point(S(24), S(88)),
			Size = new Size(S(572), S(556))
		};
		base.Controls.Add(backdropPanel);
		BackdropPanel content = new BackdropPanel
		{
			Location = new Point(0, 0),
			Size = new Size(S(556), 0)
		};
		backdropPanel.Controls.Add(content);
		GlassScrollbar sbar = new GlassScrollbar
		{
			Location = new Point(S(556), 0),
			Size = new Size(S(16), S(556))
		};
		backdropPanel.Controls.Add(sbar);
		sbar.ValueChanged += delegate(int off)
		{
			content.Top = -off;
			content.Invalidate();
		};
		backdropPanel.MouseWheel += delegate(object s, MouseEventArgs e)
		{
			sbar.HandleWheel(e.Delta);
		};

		// 分组卡片（V4：圆角 22、白 .052 玻璃底、组标题+组说明+行）
		int num3 = 0;
		foreach (FeaturePageModel page2 in pages)
		{
			int groupH = GroupHeight(page2);
			GlassPanel glassPanel = new GlassPanel
			{
				Location = new Point(0, S(num3)),
				Size = new Size(S(556), S(groupH)),
				Radius = S(22),
				Darken = 0.051f,                 // rgba(255,255,255,.052)
				GlassBorder = Color.FromArgb(0, 255, 255, 255)
			};
			content.Controls.Add(glassPanel);
			int num4 = 16;
			if (page2.Description.Length > 0)
			{
				Label value2 = new Label
				{
					Text = page2.Description,
					ForeColor = UiTheme.TextMain,
					BackColor = Color.Transparent,
					Font = UiTheme.Semi(10.1f * k),  // 13.5px
					AutoSize = false,
					Size = new Size(S(556 - 32), S(18)),
					Location = new Point(S(16), S(num4))
				};
				glassPanel.Controls.Add(value2);
				num4 += 22;
				if (page2.TopLine.Length > 0)
				{
					Label value3 = new Label
					{
						Text = page2.TopLine,
						ForeColor = UiTheme.TextFaint,
						BackColor = Color.Transparent,
						Font = UiTheme.Reg(7.5f * k), // 10px
						AutoSize = false,
						Size = new Size(S(556 - 32), S(13)),
						Location = new Point(S(16), S(num4))
					};
					glassPanel.Controls.Add(value3);
					num4 += 23;
				}
				else
				{
					num4 += 4;
				}
			}
			else
			{
				num4 = 28;
			}
			foreach (OptionModel option in page2.Options)
			{
				if (page2.IsRadio)
				{
					if (option.GradientTop != null && option.GradientBottom != null)
					{
						GradientOptionCard gradientOptionCard = new GradientOptionCard
						{
							OptionName = option.Name,
							OptionText = option.Text,
							TopColor = ParseHex(option.GradientTop),
							BottomColor = ParseHex(option.GradientBottom),
							Size = new Size(S(556 - 32), S(42)),
							Location = new Point(S(16), S(num4)),
							Font = UiTheme.Reg(8.6f * k),
							TabStop = true
						};
						gradientOptionCard.Checked = ((page2.DefaultOption != null) ? (page2.DefaultOption == option.Name) : (!glassPanel.Controls.OfType<GradientOptionCard>().Any((GradientOptionCard r) => r.Checked)));
						gradientOptionCard.CheckedChanged += delegate
						{
							RefreshDependencies();
						};
						glassPanel.Controls.Add(gradientOptionCard);
					}
					else
					{
						ToggleRadio toggleRadio = new ToggleRadio
						{
							Text = option.Text,
							OptionName = option.Name,
							Font = UiTheme.Reg(8.6f * k),
							Size = new Size(S(556 - 32), S(42)),
							Location = new Point(S(16), S(num4))
						};
						toggleRadio.Checked = ((page2.DefaultOption != null) ? (page2.DefaultOption == option.Name) : (!glassPanel.Controls.OfType<ToggleRadio>().Any((ToggleRadio r) => r.Checked)));
						toggleRadio.CheckedChanged += delegate
						{
							RefreshDependencies();
						};
						glassPanel.Controls.Add(toggleRadio);
					}
				}
				else
				{
					ToggleBox toggleBox = new ToggleBox
					{
						Text = option.Text,
						OptionName = option.Name,
						Font = UiTheme.Reg(8.6f * k),
						Size = new Size(S(556 - 32), S(42)),
						Location = new Point(S(16), S(num4)),
						Checked = option.Checked
					};
					toggleBox.CheckedChanged += delegate
					{
						RefreshDependencies();
					};
					glassPanel.Controls.Add(toggleBox);
					if (!_checks.ContainsKey(option.Name))
					{
						_checks[option.Name] = toggleBox;
					}
				}
				num4 += 42;
			}
			_blocks.Add(new Tuple<FeaturePageModel, Panel>(page2, glassPanel));
			num3 += groupH + 12;   // 逻辑坐标累加，定位时再 S()
		}
		content.Height = Math.Max(S(num3), backdropPanel.Height);
		sbar.SetRange(content.Height, backdropPanel.Height);

		// 底部固定按钮：取消(ghost) + 确认并开始(primary)，不遮挡最后一项
		RButton rButton = new RButton
		{
			Text = "确认并开始",
			Primary = true,
			Radius = S(22),
			Location = new Point(base.ClientSize.Width - S(24) - S(168), base.ClientSize.Height - S(64)),
			Size = new Size(S(168), S(44)),
			Font = UiTheme.Semi(10.5f * k)
		};
		rButton.Click += delegate
		{
			if (ValidateRequired())
			{
				Collect();
				base.DialogResult = DialogResult.OK;
				Close();
			}
		};
		base.Controls.Add(rButton);
		RButton rButton2 = new RButton
		{
			Text = "取消",
			Primary = false,
			Radius = S(22),
			Location = new Point(S(24), base.ClientSize.Height - S(64)),
			Size = new Size(S(120), S(44)),
			Font = UiTheme.Semi(10.5f * k)
		};
		rButton2.Click += delegate
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		};
		base.Controls.Add(rButton2);

		// 右上 32px 圆形 ×
		RButton rButton3 = new RButton
		{
			Text = "✕",
			Primary = false,
			Radius = S(16),
			Size = new Size(S(32), S(32)),
			Location = new Point(base.ClientSize.Width - S(24) - S(32), S(20)),
			Font = UiTheme.Reg(10.5f * k),
			TabStop = false
		};
		rButton3.Click += delegate
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		};
		base.Controls.Add(rButton3);

		base.MouseDown += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				BeginDrag();
			}
		};
		base.MouseMove += delegate
		{
			DragMove();
		};
		base.MouseUp += delegate
		{
			_dragging = false;
		};
		label.MouseDown += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				BeginDrag();
			}
		};
		label.MouseMove += delegate
		{
			DragMove();
		};
		label.MouseUp += delegate
		{
			_dragging = false;
		};
		value.MouseDown += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				BeginDrag();
			}
		};
		value.MouseMove += delegate
		{
			DragMove();
		};
		value.MouseUp += delegate
		{
			_dragging = false;
		};
		RefreshDependencies();
		UiTheme.RoundForm(this, 26);
		UiTheme.FadeIn(this);
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		try
		{
			if (Owner != null)
			{
				Rectangle scr = Screen.FromControl(Owner).WorkingArea;
				int x = Owner.Left + (Owner.Width - Width) / 2;
				int y = Owner.Top + (Owner.Height - Height) / 2;
				if (x < scr.X) x = scr.X;
				if (y < scr.Y) y = scr.Y;
				if (x + Width > scr.Right) x = scr.Right - Width;
				if (y + Height > scr.Bottom) y = scr.Bottom - Height;
				Location = new Point(x, y);
			}
			else
			{
				Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
				Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
			}
		}
		catch
		{
		}
	}

	private void BeginDrag()
	{
		_dragging = true;
		_dragPoint = Cursor.Position;
	}

	private void DragMove()
	{
		if (_dragging)
		{
			Point position = Cursor.Position;
			base.Location = new Point(base.Location.X + position.X - _dragPoint.X, base.Location.Y + position.Y - _dragPoint.Y);
			_dragPoint = position;
		}
	}

	// V4 行高统一 42；组高 = 头部（标题/说明区）+ n*42 + 底部 10
	private static int GroupHeight(FeaturePageModel page)
	{
		int head;
		if (page.Description.Length > 0)
		{
			head = page.TopLine.Length > 0 ? 61 : 42;
		}
		else
		{
			head = 28;
		}
		return head + page.Options.Count * 42 + 10;
	}

	private static Color ParseHex(string hex)
	{
		try
		{
			string text = (hex ?? "").Trim().TrimStart('#');
			if (text.Length == 6)
			{
				int num = Convert.ToInt32(text, 16);
				return Color.FromArgb((num >> 16) & 0xFF, (num >> 8) & 0xFF, num & 0xFF);
			}
		}
		catch
		{
		}
		return Color.FromArgb(35, 37, 42);
	}

	private void RefreshDependencies()
	{
		foreach (Tuple<FeaturePageModel, Panel> block in _blocks)
		{
			FeaturePageModel item = block.Item1;
			Panel item2 = block.Item2;
			if (item.DependsOn == null)
			{
				continue;
			}
			bool enabled = ((!_checks.ContainsKey(item.DependsOn)) ? SelectedContains(item.DependsOn) : _checks[item.DependsOn].Checked);
			foreach (Control control in item2.Controls)
			{
				control.Enabled = enabled;
			}
			item2.Invalidate();
		}
	}

	private bool SelectedContains(string name)
	{
		foreach (Tuple<FeaturePageModel, Panel> block in _blocks)
		{
			foreach (Control control in block.Item2.Controls)
			{
				if (control is ToggleRadio && ((ToggleRadio)control).Checked && ((ToggleRadio)control).OptionName == name)
				{
					return true;
				}
				if (control is GradientOptionCard && ((GradientOptionCard)control).Checked && ((GradientOptionCard)control).OptionName == name)
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool ValidateRequired()
	{
		foreach (Tuple<FeaturePageModel, Panel> block in _blocks)
		{
			FeaturePageModel item = block.Item1;
			Panel item2 = block.Item2;
			if (!item.IsRequired || (item.DependsOn != null && !(_checks.ContainsKey(item.DependsOn) ? _checks[item.DependsOn].Checked : SelectedContains(item.DependsOn))))
			{
				continue;
			}
			bool flag = false;
			foreach (Control control in item2.Controls)
			{
				if ((control is ToggleRadio && ((ToggleRadio)control).Checked) || (control is ToggleBox && ((ToggleBox)control).Checked) || (control is GradientOptionCard && ((GradientOptionCard)control).Checked))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				string text = ((item.Description.Length > 0) ? item.Description : "必选项");
				MessageBox.Show(this, "「" + text + "」至少需要选择一项。", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				return false;
			}
		}
		return true;
	}

	private void Collect()
	{
		Selected.Clear();
		foreach (Tuple<FeaturePageModel, Panel> block in _blocks)
		{
			FeaturePageModel item = block.Item1;
			Panel item2 = block.Item2;
			if (item.DependsOn != null && !(_checks.ContainsKey(item.DependsOn) ? _checks[item.DependsOn].Checked : SelectedContains(item.DependsOn)))
			{
				continue;
			}
			foreach (Control control in item2.Controls)
			{
				if (control is ToggleRadio && ((ToggleRadio)control).Checked)
				{
					string optionName = ((ToggleRadio)control).OptionName;
					if (!string.IsNullOrEmpty(optionName))
					{
						Selected.Add(optionName);
					}
				}
				else if (control is ToggleBox && ((ToggleBox)control).Checked)
				{
					string optionName2 = ((ToggleBox)control).OptionName;
					if (!string.IsNullOrEmpty(optionName2))
					{
						Selected.Add(optionName2);
					}
				}
				else if (control is GradientOptionCard && ((GradientOptionCard)control).Checked)
				{
					string optionName3 = ((GradientOptionCard)control).OptionName;
					if (!string.IsNullOrEmpty(optionName3))
					{
						Selected.Add(optionName3);
					}
				}
			}
		}
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		// V4 选项窗：平暗渐变背景（.opt .bg::after），壁纸 1:1 物理铺满后切逻辑坐标画边框
		UiTheme.DrawBackdropImage(e.Graphics, base.Width, base.Height, 1);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
	}
}
