using System;
using System.Collections.Generic;
using DisplayKit.LabAPI.Elements;
using UnityEngine;

namespace DisplayKit.LabAPI.Animation;

public static class DisplayAnimator
{
	private sealed class TweenTask
	{
		public DisplayElementBase Target { get; }

		public string Channel { get; }

		public float Duration { get; }

		public EasingFunction Easing { get; }

		public Action<float>? OnUpdate { get; }

		public Action? OnComplete { get; }

		public float Elapsed { get; set; }

		public float SinceLastSync { get; set; }

		public TweenTask(DisplayElementBase target, string channel, float duration, EasingFunction easing, Action<float>? onUpdate, Action? onComplete)
		{
			Target = target;
			Channel = channel;
			Duration = duration;
			Easing = easing;
			OnUpdate = onUpdate;
			OnComplete = onComplete;
		}
	}

	private static readonly List<TweenTask> Tasks = new List<TweenTask>();

	public static float SyncRateHz { get; set; } = 20f;

	public static void Tween(DisplayElementBase target, string channel, float duration, Action<float> onUpdate, EasingFunction? easing = null, Action? onComplete = null)
	{
		DisplayKitService.EnsureInitialized();
		if (!target.IsRemoved && !target.RootCanvas.IsDestroyed)
		{
			Cancel(target, channel);
			if (duration <= 0f)
			{
				onUpdate(1f);
				onComplete?.Invoke();
			}
			else
			{
				Tasks.Add(new TweenTask(target, channel, duration, easing ?? new EasingFunction(Easing.EaseOutCubic), onUpdate, onComplete));
			}
		}
	}

	public static void Delay(DisplayElementBase target, float seconds, Action callback, string? channel = null)
	{
		DisplayKitService.EnsureInitialized();
		if (!target.IsRemoved && !target.RootCanvas.IsDestroyed)
		{
			if (!string.IsNullOrEmpty(channel))
			{
				Cancel(target, channel);
			}
			if (seconds <= 0f)
			{
				callback();
			}
			else
			{
				Tasks.Add(new TweenTask(target, channel ?? Guid.NewGuid().ToString("N"), seconds, Easing.Linear, null, callback));
			}
		}
	}

	public static void Cancel(DisplayElementBase target, string channel)
	{
		for (int i = Tasks.Count - 1; i >= 0; i--)
		{
			if (Tasks[i].Target == target && Tasks[i].Channel == channel)
			{
				Tasks.RemoveAt(i);
			}
		}
	}

	public static void CancelAll(DisplayElementBase target)
	{
		for (int i = Tasks.Count - 1; i >= 0; i--)
		{
			if (Tasks[i].Target == target)
			{
				Tasks.RemoveAt(i);
			}
		}
	}

	public static void CancelAll()
	{
		Tasks.Clear();
	}

	internal static void Tick(float deltaTime)
	{
		if (Tasks.Count == 0)
		{
			return;
		}
		float stepInterval = ((SyncRateHz > 0f) ? (1f / SyncRateHz) : 0f);
		for (int i = Tasks.Count - 1; i >= 0; i--)
		{
			TweenTask task = Tasks[i];
			if (task.Target.IsRemoved || task.Target.RootCanvas.IsDestroyed)
			{
				Tasks.RemoveAt(i);
			}
			else
			{
				task.Elapsed += deltaTime;
				task.SinceLastSync += deltaTime;
				bool finished = task.Elapsed >= task.Duration;
				if (finished || !(task.SinceLastSync < stepInterval))
				{
					task.SinceLastSync = 0f;
					float normalized = (finished ? 1f : Mathf.Clamp01(task.Elapsed / task.Duration));
					task.OnUpdate?.Invoke(task.Easing(normalized));
					if (finished)
					{
						Tasks.RemoveAt(i);
						task.OnComplete?.Invoke();
					}
				}
			}
		}
	}
}
