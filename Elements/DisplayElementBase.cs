using System;
using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using DisplayKit.LabAPI.Animation;
using DisplayKit.LabAPI.Components;
using DisplayKit.LabAPI.Styling;
using UnityEngine;

namespace DisplayKit.LabAPI.Elements;

public abstract class DisplayElementBase
{
	private readonly List<DisplayElementBase> _children = new List<DisplayElementBase>();

	private readonly DisplayCanvas _rootCanvas;

	public IDisplayElement Raw { get; }

	public virtual DisplayCanvas RootCanvas => _rootCanvas;

	public DisplayElementBase? Parent { get; }

	public IReadOnlyList<DisplayElementBase> Children => _children;

	public int? Id => Raw.Id;

	public string? Name { get; set; }

	public object? Tag { get; set; }

	public bool IsRemoved { get; private set; }

	protected DisplayElementBase(IDisplayElement raw, DisplayCanvas rootCanvas, DisplayElementBase? parent)
	{
		Raw = raw;
		_rootCanvas = rootCanvas;
		Parent = parent;
	}

	internal void AttachChild(DisplayElementBase child)
	{
		_children.Add(child);
	}

	internal void DetachChild(DisplayElementBase child)
	{
		_children.Remove(child);
	}

	public DisplayBox AddBox(Action<DisplayBox>? configure = null)
	{
		EnsureAlive();
		DisplayElement raw = new DisplayElement(Raw);
		DisplayBox box = new DisplayBox(raw, RootCanvas, this);
		AttachAndSyncChild(box, (configure != null) ? ((Action)delegate
		{
			configure(box);
		}) : null);
		return box;
	}

	public DisplayBox AddBox(out DisplayBox box, Action<DisplayBox>? configure = null)
	{
		box = AddBox(configure);
		return box;
	}

	public DisplayBox AddRow(Action<DisplayBox>? configure = null)
	{
		return AddBox(delegate(DisplayBox box)
		{
			box.Row();
			configure?.Invoke(box);
		});
	}

	public DisplayBox AddColumn(Action<DisplayBox>? configure = null)
	{
		return AddBox(delegate(DisplayBox box)
		{
			box.Column();
			configure?.Invoke(box);
		});
	}

	public DisplayText AddText(string content = "", Action<DisplayText>? configure = null)
	{
		EnsureAlive();
		DisplayKit.Elements.DisplayText raw = new DisplayKit.Elements.DisplayText(Raw, content);
		DisplayText text = new DisplayText(raw, RootCanvas, this);
		AttachAndSyncChild(text, (configure != null) ? ((Action)delegate
		{
			configure(text);
		}) : null);
		return text;
	}

	public DisplayText AddText(out DisplayText text, string content = "", Action<DisplayText>? configure = null)
	{
		text = AddText(content, configure);
		return text;
	}

	public DisplayBox AddSpacer(float grow = 1f)
	{
		return AddBox(delegate(DisplayBox b)
		{
			b.FlexGrow(grow);
		});
	}

	public DisplayBox AddDivider(Color? color = null, float thickness = 1f, bool vertical = false)
	{
		return AddBox(delegate(DisplayBox b)
		{
			b.Background(color ?? UiColor.GlassBorder);
			if (vertical)
			{
				b.Width(thickness.Px()).Height(UiLength.Full);
			}
			else
			{
				b.Width(UiLength.Full).Height(thickness.Px());
			}
		});
	}

	public TComponent AddComponent<TComponent>(Func<DisplayElementBase, TComponent> factory) where TComponent : UiComponent
	{
		EnsureAlive();
		return factory(this);
	}

	public DisplayElementBase? Find(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		foreach (DisplayElementBase child in _children)
		{
			if (child.Name == name)
			{
				return child;
			}
			DisplayElementBase nested = child.Find(name);
			if (nested != null)
			{
				return nested;
			}
		}
		return null;
	}

	public T? Find<T>(string name) where T : DisplayElementBase
	{
		return Find(name) as T;
	}

	public virtual void Remove()
	{
		if (!IsRemoved)
		{
			if (this is DisplayCanvas canvas)
			{
				canvas.Destroy();
				return;
			}
			MarkSubtreeRemovedAndCancelAnimations();
			Parent?.DetachChild(this);
			Raw.Parent?.Children.Remove(Raw);
			RootCanvas.InternalRemoveElementSubtree(this);
		}
	}

	public void ClearChildren()
	{
		for (int i = _children.Count - 1; i >= 0; i--)
		{
			_children[i].Remove();
		}
	}

	internal void MarkSubtreeRemovedAndCancelAnimations()
	{
		IsRemoved = true;
		DisplayAnimator.CancelAll(this);
		for (int i = 0; i < _children.Count; i++)
		{
			_children[i].MarkSubtreeRemovedAndCancelAnimations();
		}
	}

	protected void EnsureAlive()
	{
		if (IsRemoved || RootCanvas.IsDestroyed)
		{
			throw new ObjectDisposedException(GetType().Name, "Cannot operate on a removed element or destroyed canvas.");
		}
	}

	private void AttachAndSyncChild(DisplayElementBase child, Action? configure)
	{
		AttachChild(child);
		RootCanvas.InternalRegisterElement(child);
		RootCanvas.BeginDeferredAdd();
		try
		{
			configure?.Invoke();
		}
		finally
		{
			RootCanvas.EndDeferredAdd(child);
		}
	}
}
