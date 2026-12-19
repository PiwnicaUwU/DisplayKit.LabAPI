using System;
using System.Globalization;
using UnityEngine;

namespace DisplayKit.LabAPI.Styling;

public static class UiColor
{
	public static Color Transparent => new Color(0f, 0f, 0f, 0f);

	public static Color GlassDark => new Color(0.06f, 0.08f, 0.12f, 0.82f);

	public static Color GlassPanel => new Color(0.09f, 0.12f, 0.18f, 0.88f);

	public static Color GlassBorder => new Color(1f, 1f, 1f, 0.14f);

	public static Color AccentBlue => Hex("#38BDF8");

	public static Color AccentGreen => Hex("#22C55E");

	public static Color AccentAmber => Hex("#F59E0B");

	public static Color AccentRed => Hex("#EF4444");

	public static Color TextMuted => new Color(0.76f, 0.81f, 0.88f, 1f);

	public static Color Black(float alpha = 1f)
	{
		return new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
	}

	public static Color White(float alpha = 1f)
	{
		return new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
	}

	public static Color Rgb(byte r, byte g, byte b)
	{
		return new Color32(r, g, b, byte.MaxValue);
	}

	public static Color Rgba(byte r, byte g, byte b, float alpha)
	{
		return new Color((float)(int)r / 255f, (float)(int)g / 255f, (float)(int)b / 255f, Mathf.Clamp01(alpha));
	}

	public static Color WithAlpha(this Color color, float alpha)
	{
		return new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
	}

	public static Color Hex(string hex)
	{
		if (string.IsNullOrWhiteSpace(hex))
		{
			throw new ArgumentException("Hex color string cannot be empty.", "hex");
		}
		string span = hex.Trim();
		if (span[0] == '#')
		{
			string text = span;
			span = text.Substring(1, text.Length - 1);
		}
		int length = span.Length;
		if ((uint)(length - 3) <= 1u)
		{
			char[] expanded = new char[span.Length * 2];
			for (int i = 0; i < span.Length; i++)
			{
				expanded[i * 2] = span[i];
				expanded[i * 2 + 1] = span[i];
			}
			span = new string(expanded);
		}
		length = span.Length;
		if ((length != 6 && length != 8) || 1 == 0)
		{
			throw new FormatException("Unsupported hex color format: '" + hex + "'.");
		}
		byte r = byte.Parse(span.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		byte g = byte.Parse(span.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		byte b = byte.Parse(span.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		byte a = ((span.Length == 8) ? byte.Parse(span.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) : byte.MaxValue);
		return new Color32(r, g, b, a);
	}
}
