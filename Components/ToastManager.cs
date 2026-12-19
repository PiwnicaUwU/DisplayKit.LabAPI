using System.Collections.Generic;
using DisplayKit.Enums;
using DisplayKit.LabAPI.Animation;
using DisplayKit.LabAPI.Elements;
using DisplayKit.LabAPI.Styling;
using LabApi.Features.Wrappers;
using UnityEngine;
using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Components;

public sealed class ToastManager
{
	private readonly Queue<DisplayBox> _activeToasts = new Queue<DisplayBox>();

	public DisplayCanvas Canvas { get; }

	public DisplayBox Stack { get; }

	public int MaxVisible { get; set; } = 4;

	private ToastManager(DisplayCanvas canvas, DisplayBox stack)
	{
		Canvas = canvas;
		Stack = stack;
	}

	public static ToastManager CreateGlobal(UiAnchor anchor = UiAnchor.TopRight, int sortOrder = 500)
	{
		ToastManager toastManager = CreateCore(anchor, sortOrder);
		toastManager.Canvas.SpawnGlobal();
		return toastManager;
	}

	public static ToastManager CreateFor(Player player, UiAnchor anchor = UiAnchor.TopRight, int sortOrder = 500)
	{
		ToastManager toastManager = CreateCore(anchor, sortOrder);
		toastManager.Canvas.Spawn(player);
		return toastManager;
	}

	private static ToastManager CreateCore(UiAnchor anchor, int sortOrder)
	{
		DisplayBox stack = null;
		return new ToastManager(DisplayCanvas.Create(delegate(DisplayCanvas c)
		{
			c.WithSortOrder(sortOrder).FullScreen().WithBox(out stack, delegate(DisplayBox s)
			{
				s.Anchor(anchor, 20.Px(), 20.Px()).Column().Width(320.Px());
			});
		}), stack);
	}

	public void Show(string title, string message, ToastKind kind = ToastKind.Info, float duration = 4f)
	{
		if (Canvas.IsDestroyed)
		{
			return;
		}
		while (_activeToasts.Count >= MaxVisible)
		{
			DisplayBox oldest = _activeToasts.Dequeue();
			if (!oldest.IsRemoved)
			{
				oldest.Remove();
			}
		}
		Color accent = kind switch
		{
			ToastKind.Success => UiColor.AccentGreen, 
			ToastKind.Warning => UiColor.AccentAmber, 
			ToastKind.Error => UiColor.AccentRed, 
			_ => UiColor.AccentBlue, 
		};
		DisplayBox toast = Stack.AddBox(delegate(DisplayBox card)
		{
			card.Column().FullWidth().MarginBottom(8.Px())
				.Padding(10.Px(), 14.Px())
				.Background(UiColor.GlassDark)
				.Border(1f, UiColor.GlassBorder, 8.Px())
				.BorderLeftColor(accent)
				.BorderLeftWidth(4f)
				.WithText(title, delegate(DisplayText t)
				{
					t.Font(FontType.RobotoBold).FontSize(14f).Color(Color.white);
				})
				.WithText(message, delegate(DisplayText t)
				{
					t.Font(FontType.RobotoRegular).FontSize(12f).Color(UiColor.TextMuted)
						.TextWrap(WhiteSpace.Normal)
						.MarginTop(3.Px());
				});
		});
		_activeToasts.Enqueue(toast);
		toast.FadeIn(0.2f);
		DisplayAnimator.Delay(toast, duration, delegate
		{
			if (!toast.IsRemoved)
			{
				toast.FadeOut(0.3f, removeOnComplete: true);
			}
		}, "toast-dismiss");
	}

	public void Destroy()
	{
		Canvas.Destroy();
	}
}
