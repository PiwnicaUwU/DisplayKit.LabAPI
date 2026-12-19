using DisplayKit.LabAPI.Elements;

namespace DisplayKit.LabAPI.Components;

public abstract class UiComponent
{
	public DisplayBox Root { get; }

	protected UiComponent(DisplayBox root)
	{
		Root = root;
	}

	public void SetVisible(bool visible)
	{
		Root.Collapsed(!visible);
	}

	public virtual void Remove()
	{
		Root.Remove();
	}
}
