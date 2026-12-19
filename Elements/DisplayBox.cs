using DisplayKit.Elements;
using DisplayKit.Interfaces;

namespace DisplayKit.LabAPI.Elements;

public sealed class DisplayBox : StyledElement<DisplayBox>
{
	public new DisplayElement Raw { get; }

	internal DisplayBox(DisplayElement raw, DisplayCanvas rootCanvas, DisplayElementBase parent)
		: base((IDisplayElement)raw, rootCanvas, parent)
	{
		Raw = raw;
	}
}
