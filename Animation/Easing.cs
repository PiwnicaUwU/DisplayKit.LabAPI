using System;
using UnityEngine;

namespace DisplayKit.LabAPI.Animation;

public static class Easing
{
	public static float Linear(float t)
	{
		return t;
	}

	public static float EaseInQuad(float t)
	{
		return t * t;
	}

	public static float EaseOutQuad(float t)
	{
		return 1f - (1f - t) * (1f - t);
	}

	public static float EaseInOutQuad(float t)
	{
		if (!(t < 0.5f))
		{
			return 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
		}
		return 2f * t * t;
	}

	public static float EaseInCubic(float t)
	{
		return t * t * t;
	}

	public static float EaseOutCubic(float t)
	{
		return 1f - Mathf.Pow(1f - t, 3f);
	}

	public static float EaseInOutCubic(float t)
	{
		if (!(t < 0.5f))
		{
			return 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
		}
		return 4f * t * t * t;
	}

	public static float EaseOutSine(float t)
	{
		return Mathf.Sin(t * (float)Math.PI / 2f);
	}

	public static float EaseOutBack(float t)
	{
		return 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
	}
}
