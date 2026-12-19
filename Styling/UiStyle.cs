using System;
using DisplayKit.LabAPI.Elements;

namespace DisplayKit.LabAPI.Styling;

public sealed class UiStyle
{
	private readonly Action<DisplayElementBase> _apply;

	public UiStyle(Action<DisplayElementBase> apply)
	{
		_apply = apply ?? throw new ArgumentNullException("apply");
	}

	public void ApplyTo(DisplayElementBase element)
	{
		_apply(element);
	}

	public UiStyle Combine(UiStyle other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		return new UiStyle(delegate(DisplayElementBase el)
		{
			_apply(el);
			other._apply(el);
		});
	}

	public static UiStyle Create(Action<DisplayElementBase> apply)
	{
		return new UiStyle(apply);
	}
}
