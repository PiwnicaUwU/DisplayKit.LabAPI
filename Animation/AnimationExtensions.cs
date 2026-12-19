using System;
using DisplayKit.LabAPI.Elements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Animation;

public static class AnimationExtensions
{
	public static TSelf FadeTo<TSelf>(this TSelf element, float targetOpacity, float duration, EasingFunction? easing = null, Action? onComplete = null) where TSelf : StyledElement<TSelf>
	{
		float start = ((element.Raw.Display.Opacity.keyword == StyleKeyword.Undefined) ? element.Raw.Display.Opacity.value : 1f);
		DisplayAnimator.Tween(element, "opacity", duration, delegate(float t)
		{
			element.Opacity(Mathf.Lerp(start, targetOpacity, t));
		}, easing, onComplete);
		return element;
	}

	public static TSelf FadeIn<TSelf>(this TSelf element, float duration = 0.25f, EasingFunction? easing = null, Action? onComplete = null) where TSelf : StyledElement<TSelf>
	{
		return element.Visible().Opacity(0f).FadeTo(1f, duration, easing, onComplete);
	}

	public static TSelf FadeOut<TSelf>(this TSelf element, float duration = 0.25f, bool removeOnComplete = false, EasingFunction? easing = null, Action? onComplete = null) where TSelf : StyledElement<TSelf>
	{
		return element.FadeTo(0f, duration, easing, delegate
		{
			if (removeOnComplete)
			{
				element.Remove();
			}
			else
			{
				element.Hidden();
			}
			onComplete?.Invoke();
		});
	}

	public static TSelf ScaleTo<TSelf>(this TSelf element, Vector2 targetScale, float duration, EasingFunction? easing = null, Action? onComplete = null) where TSelf : StyledElement<TSelf>
	{
		Vector2 start = ((element.Raw.Transform.Scale.keyword == StyleKeyword.Undefined) ? ((Vector2)element.Raw.Transform.Scale.value.value) : Vector2.one);
		DisplayAnimator.Tween(element, "scale", duration, delegate(float t)
		{
			element.Scale(Vector2.LerpUnclamped(start, targetScale, t));
		}, easing ?? new EasingFunction(Easing.EaseOutBack), onComplete);
		return element;
	}

	public static TSelf After<TSelf>(this TSelf element, float delaySeconds, Action<TSelf> action) where TSelf : StyledElement<TSelf>
	{
		DisplayAnimator.Delay(element, delaySeconds, delegate
		{
			action(element);
		});
		return element;
	}
}
