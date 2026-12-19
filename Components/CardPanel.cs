using System;
using DisplayKit.Enums;
using DisplayKit.LabAPI.Elements;
using DisplayKit.LabAPI.Styling;
using UnityEngine;
using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Components;

public sealed class CardPanel : UiComponent
{
	public DisplayBox Header { get; }

	public DisplayText Title { get; }

	public DisplayText? Subtitle { get; }

	public DisplayBox Body { get; }

	public CardPanel(DisplayElementBase parent, string title, string? subtitle = null, Color? accentColor = null)
		: base(parent.AddBox())
	{
		Color accent = accentColor ?? UiColor.AccentBlue;
		base.Root.Column().MinWidth(260.Px()).Background(UiColor.GlassPanel)
			.Border(1f, UiColor.GlassBorder, 10.Px())
			.BorderTopColor(accent)
			.BorderTopWidth(3f)
			.Overflow(Overflow.Hidden);
		Header = base.Root.AddColumn(delegate(DisplayBox h)
		{
			h.Padding(10.Px(), 14.Px()).Background(UiColor.Black(0.25f));
		});
		Title = Header.AddText(title, delegate(DisplayText t)
		{
			t.Font(FontType.RobotoBold).FontSize(16f).Color(Color.white);
		});
		if (!string.IsNullOrEmpty(subtitle))
		{
			Subtitle = Header.AddText(subtitle, delegate(DisplayText t)
			{
				t.Font(FontType.RobotoRegular).FontSize(12f).Color(UiColor.TextMuted)
					.MarginTop(2.Px());
			});
		}
		base.Root.AddDivider(UiColor.GlassBorder);
		Body = base.Root.AddColumn(delegate(DisplayBox b)
		{
			b.Padding(12.Px(), 14.Px());
		});
	}

	public CardPanel ConfigureBody(Action<DisplayBox> configure)
	{
		configure(Body);
		return this;
	}
}
