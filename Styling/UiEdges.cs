using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Styling;

public readonly struct UiEdges
{
	public StyleLength Top { get; }

	public StyleLength Right { get; }

	public StyleLength Bottom { get; }

	public StyleLength Left { get; }

	public UiEdges(StyleLength top, StyleLength right, StyleLength bottom, StyleLength left)
	{
		Top = top;
		Right = right;
		Bottom = bottom;
		Left = left;
	}

	public UiEdges(StyleLength all)
		: this(all, all, all, all)
	{
	}

	public UiEdges(StyleLength vertical, StyleLength horizontal)
		: this(vertical, horizontal, vertical, horizontal)
	{
	}

	public static UiEdges All(StyleLength value)
	{
		return new UiEdges(value);
	}

	public static UiEdges Symmetric(StyleLength vertical, StyleLength horizontal)
	{
		return new UiEdges(vertical, horizontal);
	}

	public static UiEdges Only(StyleLength? top = null, StyleLength? right = null, StyleLength? bottom = null, StyleLength? left = null)
	{
		return new UiEdges(top ?? UiLength.Null, right ?? UiLength.Null, bottom ?? UiLength.Null, left ?? UiLength.Null);
	}

	public static implicit operator UiEdges(StyleLength all)
	{
		return new UiEdges(all);
	}
}
