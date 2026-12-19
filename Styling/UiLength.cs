using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Styling;

public static class UiLength
{
	public static StyleLength Auto => new StyleLength(StyleKeyword.Auto);

	public static StyleLength None => new StyleLength(StyleKeyword.None);

	public static StyleLength Initial => new StyleLength(StyleKeyword.Initial);

	public static StyleLength Null => new StyleLength(StyleKeyword.Null);

	public static StyleLength Zero => new StyleLength(new Length(0f, LengthUnit.Pixel));

	public static StyleLength Full => new StyleLength(new Length(100f, LengthUnit.Percent));

	public static StyleLength Half => new StyleLength(new Length(50f, LengthUnit.Percent));

	public static StyleLength Px(this float value)
	{
		return new StyleLength(new Length(value, LengthUnit.Pixel));
	}

	public static StyleLength Px(this int value)
	{
		return new StyleLength(new Length(value, LengthUnit.Pixel));
	}

	public static StyleLength Percent(this float value)
	{
		return new StyleLength(new Length(value, LengthUnit.Percent));
	}

	public static StyleLength Percent(this int value)
	{
		return new StyleLength(new Length(value, LengthUnit.Percent));
	}

	public static Length PxLength(this float value)
	{
		return new Length(value, LengthUnit.Pixel);
	}

	public static Length PxLength(this int value)
	{
		return new Length(value, LengthUnit.Pixel);
	}

	public static Length PercentLength(this float value)
	{
		return new Length(value, LengthUnit.Percent);
	}

	public static Length PercentLength(this int value)
	{
		return new Length(value, LengthUnit.Percent);
	}
}
