using System;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using DisplayKit.LabAPI.Styling;
using UnityEngine;

namespace DisplayKit.LabAPI.Elements;

public sealed class DisplayText : StyledElement<DisplayText>
{
	public new DisplayKit.Elements.DisplayText Raw { get; }

	public string Content
	{
		get
		{
			return Raw.Content ?? string.Empty;
		}
		set
		{
			string normalized = value ?? string.Empty;
			if (!string.Equals(Raw.Content, normalized, StringComparison.Ordinal))
			{
				Raw.Content = normalized;
			}
		}
	}

	internal DisplayText(DisplayKit.Elements.DisplayText raw, DisplayCanvas rootCanvas, DisplayElementBase parent)
		: base((IDisplayElement)raw, rootCanvas, parent)
	{
		Raw = raw;
	}

	public DisplayText Text(string content)
	{
		Content = content;
		return this;
	}

	public DisplayText ClearText()
	{
		return Text(string.Empty);
	}

	public DisplayText Color(Color color)
	{
		return TextColor(color);
	}

	public DisplayText Color(string hex)
	{
		return TextColor(UiColor.Hex(hex));
	}
}
