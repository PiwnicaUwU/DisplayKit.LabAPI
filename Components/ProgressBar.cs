using System;
using DisplayKit.Enums;
using DisplayKit.LabAPI.Animation;
using DisplayKit.LabAPI.Elements;
using DisplayKit.LabAPI.Styling;
using UnityEngine;
using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Components;

public sealed class ProgressBar : UiComponent
{
	private float _progress;

	private bool _vertical;

	private Func<float, string>? _labelFormatter;

	public DisplayBox Fill { get; }

	public DisplayText? Label { get; private set; }

	public float Progress => _progress;

	public ProgressBar(DisplayElementBase parent, float initialProgress = 0f, bool vertical = false)
		: base(parent.AddBox())
	{
		ProgressBar progressBar = this;
		_vertical = vertical;
		_progress = Mathf.Clamp01(initialProgress);
		base.Root.Width(vertical ? 14.Px() : 240.Px()).Height(vertical ? 160.Px() : 16.Px()).Background(UiColor.Black(0.65f))
			.Border(1f, UiColor.GlassBorder, 6.Px())
			.Overflow(Overflow.Hidden)
			.Relative();
		Fill = base.Root.AddBox(delegate(DisplayBox f)
		{
			f.Absolute().Background(UiColor.AccentBlue).BorderRadius(5.Px());
			if (vertical)
			{
				f.Left(UiLength.Zero).Right(UiLength.Zero).Bottom(UiLength.Zero)
					.Height((progressBar._progress * 100f).Percent());
			}
			else
			{
				f.Left(UiLength.Zero).Top(UiLength.Zero).Bottom(UiLength.Zero)
					.Width((progressBar._progress * 100f).Percent());
			}
		});
	}

	public ProgressBar WithColors(Color fillColor, Color? trackColor = null)
	{
		Fill.Background(fillColor);
		if (trackColor.HasValue)
		{
			base.Root.Background(trackColor.Value);
		}
		return this;
	}

	public ProgressBar WithSize(StyleLength width, StyleLength height)
	{
		base.Root.Size(width, height);
		return this;
	}

	public ProgressBar WithPercentageLabel(Func<float, string>? formatter = null, float fontSize = 12f)
	{
		_labelFormatter = formatter ?? ((Func<float, string>)((float p) => $"{Mathf.RoundToInt(p * 100f)}%"));
		if (Label == null)
		{
			DisplayText displayText = (Label = base.Root.AddText(string.Empty, delegate(DisplayText t)
			{
				t.FullScreen().Font(FontType.RobotoBold).FontSize(fontSize)
					.TextAlign(TextAnchor.MiddleCenter)
					.Color(Color.white)
					.TextShadow(1f, 1f, 2f, UiColor.Black(0.85f));
			}));
		}
		Label.Text(_labelFormatter(_progress));
		return this;
	}

	public ProgressBar SetProgress(float value)
	{
		float clamped = Mathf.Clamp01(value);
		if (Mathf.Approximately(_progress, clamped))
		{
			return this;
		}
		_progress = clamped;
		if (_vertical)
		{
			Fill.Height((_progress * 100f).Percent());
		}
		else
		{
			Fill.Width((_progress * 100f).Percent());
		}
		if (Label != null && _labelFormatter != null)
		{
			Label.Text(_labelFormatter(_progress));
		}
		return this;
	}

	public ProgressBar AnimateTo(float targetValue, float duration = 0.25f, DisplayKit.LabAPI.Animation.EasingFunction? easing = null)
	{
		float start = _progress;
		float clampedTarget = Mathf.Clamp01(targetValue);
		DisplayAnimator.Tween(Fill, "progress", duration, delegate(float t)
		{
			SetProgress(Mathf.Lerp(start, clampedTarget, t));
		}, easing ?? new DisplayKit.LabAPI.Animation.EasingFunction(Easing.EaseOutCubic));
		return this;
	}
}
