using System;
using DisplayKit.Enums;
using DisplayKit.Interfaces;
using DisplayKit.LabAPI.Components;
using DisplayKit.LabAPI.Styling;
using UnityEngine;
using UnityEngine.UIElements;

namespace DisplayKit.LabAPI.Elements;

public abstract class StyledElement<TSelf> : DisplayElementBase where TSelf : StyledElement<TSelf>
{
	protected TSelf Self => (TSelf)this;

	protected StyledElement(IDisplayElement raw, DisplayCanvas rootCanvas, DisplayElementBase? parent)
		: base(raw, rootCanvas, parent)
	{
	}

	public TSelf Named(string name)
	{
		base.Name = name;
		return Self;
	}

	public TSelf WithTag(object? tag)
	{
		base.Tag = tag;
		return Self;
	}

	public TSelf Apply(UiStyle style)
	{
		style.ApplyTo(this);
		return Self;
	}

	public TSelf Configure(Action<TSelf> configure)
	{
		configure(Self);
		return Self;
	}

	public TSelf If(bool condition, Action<TSelf> whenTrue, Action<TSelf>? whenFalse = null)
	{
		if (condition)
		{
			whenTrue(Self);
		}
		else
		{
			whenFalse?.Invoke(Self);
		}
		return Self;
	}

	public TSelf WithBox(Action<DisplayBox>? configure = null)
	{
		AddBox(configure);
		return Self;
	}

	public TSelf WithBox(out DisplayBox box, Action<DisplayBox>? configure = null)
	{
		box = AddBox(configure);
		return Self;
	}

	public TSelf WithRow(Action<DisplayBox>? configure = null)
	{
		AddRow(configure);
		return Self;
	}

	public TSelf WithColumn(Action<DisplayBox>? configure = null)
	{
		AddColumn(configure);
		return Self;
	}

	public TSelf WithText(string content = "", Action<DisplayText>? configure = null)
	{
		AddText(content, configure);
		return Self;
	}

	public TSelf WithText(out DisplayText text, string content = "", Action<DisplayText>? configure = null)
	{
		text = AddText(content, configure);
		return Self;
	}

	public TSelf WithSpacer(float grow = 1f)
	{
		AddSpacer(grow);
		return Self;
	}

	public TSelf WithDivider(Color? color = null, float thickness = 1f, bool vertical = false)
	{
		AddDivider(color, thickness, vertical);
		return Self;
	}

	public TSelf WithProgressBar(out DisplayKit.LabAPI.Components.ProgressBar progressBar, float initialProgress = 0f, Action<DisplayKit.LabAPI.Components.ProgressBar>? configure = null)
	{
		progressBar = new DisplayKit.LabAPI.Components.ProgressBar(this, initialProgress);
		configure?.Invoke(progressBar);
		return Self;
	}

	public TSelf Opacity(float opacity)
	{
		return Opacity(new StyleFloat(Mathf.Clamp01(opacity)));
	}

	public TSelf Opacity(StyleFloat opacity)
	{
		if (base.Raw.Display.Opacity != opacity)
		{
			base.Raw.Display.Opacity = opacity;
		}
		return Self;
	}

	public TSelf Display(DisplayStyle style)
	{
		return Display(new StyleEnum<DisplayStyle>(style));
	}

	public TSelf Display(StyleEnum<DisplayStyle> style)
	{
		if (base.Raw.Display.Display != style)
		{
			base.Raw.Display.Display = style;
		}
		return Self;
	}

	public TSelf Collapsed(bool collapsed = true)
	{
		return Display(collapsed ? DisplayStyle.None : DisplayStyle.Flex);
	}

	public TSelf Visibility(Visibility visibility)
	{
		return Visibility(new StyleEnum<Visibility>(visibility));
	}

	public TSelf Visibility(StyleEnum<Visibility> visibility)
	{
		if (base.Raw.Display.Visibility != visibility)
		{
			base.Raw.Display.Visibility = visibility;
		}
		return Self;
	}

	public TSelf Visible(bool visible = true)
	{
		return Visibility((!visible) ? UnityEngine.UIElements.Visibility.Hidden : UnityEngine.UIElements.Visibility.Visible);
	}

	public TSelf Hidden()
	{
		return Visible(visible: false);
	}

	public TSelf Overflow(Overflow overflow)
	{
		return Overflow(new StyleEnum<Overflow>(overflow));
	}

	public TSelf Overflow(StyleEnum<Overflow> overflow)
	{
		if (base.Raw.Display.Overflow != overflow)
		{
			base.Raw.Display.Overflow = overflow;
		}
		return Self;
	}

	public TSelf Position(Position position)
	{
		return Position(new StyleEnum<Position>(position));
	}

	public TSelf Position(StyleEnum<Position> position)
	{
		if (base.Raw.Position.Position != position)
		{
			base.Raw.Position.Position = position;
		}
		return Self;
	}

	public TSelf Absolute()
	{
		return Position(UnityEngine.UIElements.Position.Absolute);
	}

	public TSelf Relative()
	{
		return Position(UnityEngine.UIElements.Position.Relative);
	}

	public TSelf Top(StyleLength value)
	{
		if (base.Raw.Position.Top != value)
		{
			base.Raw.Position.Top = value;
		}
		return Self;
	}

	public TSelf Bottom(StyleLength value)
	{
		if (base.Raw.Position.Bottom != value)
		{
			base.Raw.Position.Bottom = value;
		}
		return Self;
	}

	public TSelf Left(StyleLength value)
	{
		if (base.Raw.Position.Left != value)
		{
			base.Raw.Position.Left = value;
		}
		return Self;
	}

	public TSelf Right(StyleLength value)
	{
		if (base.Raw.Position.Right != value)
		{
			base.Raw.Position.Right = value;
		}
		return Self;
	}

	public TSelf Inset(StyleLength all)
	{
		return Top(all).Right(all).Bottom(all).Left(all);
	}

	public TSelf Inset(StyleLength vertical, StyleLength horizontal)
	{
		return Top(vertical).Bottom(vertical).Left(horizontal).Right(horizontal);
	}

	public TSelf Inset(UiEdges edges)
	{
		return Top(edges.Top).Right(edges.Right).Bottom(edges.Bottom).Left(edges.Left);
	}

	public TSelf Anchor(UiAnchor anchor, StyleLength? offsetX = null, StyleLength? offsetY = null)
	{
		StyleLength ox = offsetX ?? UiLength.Zero;
		StyleLength oy = offsetY ?? UiLength.Zero;
		Absolute();
		Top(UiLength.Null).Bottom(UiLength.Null).Left(UiLength.Null).Right(UiLength.Null);
		return anchor switch
		{
			UiAnchor.TopLeft => Left(ox).Top(oy).Translate(UiLength.Null), 
			UiAnchor.TopCenter => Left(UiLength.Half).Top(oy).Translate((-50f).PercentLength(), 0f.PxLength()), 
			UiAnchor.TopRight => Right(ox).Top(oy).Translate(UiLength.Null), 
			UiAnchor.MiddleLeft => Left(ox).Top(UiLength.Half).Translate(0f.PxLength(), (-50f).PercentLength()), 
			UiAnchor.MiddleCenter => Left(UiLength.Half).Top(UiLength.Half).Translate((-50f).PercentLength(), (-50f).PercentLength()), 
			UiAnchor.MiddleRight => Right(ox).Top(UiLength.Half).Translate(0f.PxLength(), (-50f).PercentLength()), 
			UiAnchor.BottomLeft => Left(ox).Bottom(oy).Translate(UiLength.Null), 
			UiAnchor.BottomCenter => Left(UiLength.Half).Bottom(oy).Translate((-50f).PercentLength(), 0f.PxLength()), 
			UiAnchor.BottomRight => Right(ox).Bottom(oy).Translate(UiLength.Null), 
			UiAnchor.StretchTop => Left(ox).Right(ox).Top(oy).Translate(UiLength.Null), 
			UiAnchor.StretchBottom => Left(ox).Right(ox).Bottom(oy).Translate(UiLength.Null), 
			UiAnchor.StretchLeft => Left(ox).Top(oy).Bottom(oy).Translate(UiLength.Null), 
			UiAnchor.StretchRight => Right(ox).Top(oy).Bottom(oy).Translate(UiLength.Null), 
			UiAnchor.FullScreen => Left(ox).Right(ox).Top(oy).Bottom(oy)
				.Translate(UiLength.Null), 
			_ => Self, 
		};
	}

	public TSelf FullScreen()
	{
		return Absolute().Inset(UiLength.Zero);
	}

	public TSelf Width(StyleLength value)
	{
		if (base.Raw.Size.Width != value)
		{
			base.Raw.Size.Width = value;
		}
		return Self;
	}

	public TSelf Height(StyleLength value)
	{
		if (base.Raw.Size.Height != value)
		{
			base.Raw.Size.Height = value;
		}
		return Self;
	}

	public TSelf Size(StyleLength width, StyleLength height)
	{
		return Width(width).Height(height);
	}

	public TSelf Size(StyleLength square)
	{
		return Width(square).Height(square);
	}

	public TSelf FullWidth()
	{
		return Width(UiLength.Full);
	}

	public TSelf FullHeight()
	{
		return Height(UiLength.Full);
	}

	public TSelf FullSize()
	{
		return Width(UiLength.Full).Height(UiLength.Full);
	}

	public TSelf MinWidth(StyleLength value)
	{
		if (base.Raw.Size.MinWidth != value)
		{
			base.Raw.Size.MinWidth = value;
		}
		return Self;
	}

	public TSelf MinHeight(StyleLength value)
	{
		if (base.Raw.Size.MinHeight != value)
		{
			base.Raw.Size.MinHeight = value;
		}
		return Self;
	}

	public TSelf MaxWidth(StyleLength value)
	{
		if (base.Raw.Size.MaxWidth != value)
		{
			base.Raw.Size.MaxWidth = value;
		}
		return Self;
	}

	public TSelf MaxHeight(StyleLength value)
	{
		if (base.Raw.Size.MaxHeight != value)
		{
			base.Raw.Size.MaxHeight = value;
		}
		return Self;
	}

	public TSelf FlexDirection(FlexDirection direction)
	{
		return FlexDirection(new StyleEnum<FlexDirection>(direction));
	}

	public TSelf FlexDirection(StyleEnum<FlexDirection> direction)
	{
		if (base.Raw.Flex.Direction != direction)
		{
			base.Raw.Flex.Direction = direction;
		}
		return Self;
	}

	public TSelf Row()
	{
		return FlexDirection(UnityEngine.UIElements.FlexDirection.Row);
	}

	public TSelf RowReverse()
	{
		return FlexDirection(UnityEngine.UIElements.FlexDirection.RowReverse);
	}

	public TSelf Column()
	{
		return FlexDirection(UnityEngine.UIElements.FlexDirection.Column);
	}

	public TSelf ColumnReverse()
	{
		return FlexDirection(UnityEngine.UIElements.FlexDirection.ColumnReverse);
	}

	public TSelf FlexWrap(Wrap wrap)
	{
		return FlexWrap(new StyleEnum<Wrap>(wrap));
	}

	public TSelf FlexWrap(StyleEnum<Wrap> wrap)
	{
		if (base.Raw.Flex.Wrap != wrap)
		{
			base.Raw.Flex.Wrap = wrap;
		}
		return Self;
	}

	public TSelf FlexGrow(float grow)
	{
		return FlexGrow(new StyleFloat(grow));
	}

	public TSelf FlexGrow(StyleFloat grow)
	{
		if (base.Raw.Flex.Grow != grow)
		{
			base.Raw.Flex.Grow = grow;
		}
		return Self;
	}

	public TSelf FlexShrink(float shrink)
	{
		return FlexShrink(new StyleFloat(shrink));
	}

	public TSelf FlexShrink(StyleFloat shrink)
	{
		if (base.Raw.Flex.Shrink != shrink)
		{
			base.Raw.Flex.Shrink = shrink;
		}
		return Self;
	}

	public TSelf FlexBasis(StyleLength basis)
	{
		if (base.Raw.Flex.Basis != basis)
		{
			base.Raw.Flex.Basis = basis;
		}
		return Self;
	}

	public TSelf Flex(float grow, float shrink = 1f, StyleLength? basis = null)
	{
		return FlexGrow(grow).FlexShrink(shrink).FlexBasis(basis ?? UiLength.Auto);
	}

	public TSelf AlignItems(Align align)
	{
		return AlignItems(new StyleEnum<Align>(align));
	}

	public TSelf AlignItems(StyleEnum<Align> align)
	{
		if (base.Raw.Align.AlignItems != align)
		{
			base.Raw.Align.AlignItems = align;
		}
		return Self;
	}

	public TSelf JustifyContent(Justify justify)
	{
		return JustifyContent(new StyleEnum<Justify>(justify));
	}

	public TSelf JustifyContent(StyleEnum<Justify> justify)
	{
		if (base.Raw.Align.JustifyContent != justify)
		{
			base.Raw.Align.JustifyContent = justify;
		}
		return Self;
	}

	public TSelf AlignSelf(Align align)
	{
		return AlignSelf(new StyleEnum<Align>(align));
	}

	public TSelf AlignSelf(StyleEnum<Align> align)
	{
		if (base.Raw.Align.AlignSelf != align)
		{
			base.Raw.Align.AlignSelf = align;
		}
		return Self;
	}

	public TSelf AlignContent(Align align)
	{
		return AlignContent(new StyleEnum<Align>(align));
	}

	public TSelf AlignContent(StyleEnum<Align> align)
	{
		if (base.Raw.Align.AlignContent != align)
		{
			base.Raw.Align.AlignContent = align;
		}
		return Self;
	}

	public TSelf CenterContent()
	{
		return AlignItems(Align.Center).JustifyContent(Justify.Center);
	}

	public TSelf MarginTop(StyleLength value)
	{
		if (base.Raw.Spacing.MarginTop != value)
		{
			base.Raw.Spacing.MarginTop = value;
		}
		return Self;
	}

	public TSelf MarginBottom(StyleLength value)
	{
		if (base.Raw.Spacing.MarginBottom != value)
		{
			base.Raw.Spacing.MarginBottom = value;
		}
		return Self;
	}

	public TSelf MarginLeft(StyleLength value)
	{
		if (base.Raw.Spacing.MarginLeft != value)
		{
			base.Raw.Spacing.MarginLeft = value;
		}
		return Self;
	}

	public TSelf MarginRight(StyleLength value)
	{
		if (base.Raw.Spacing.MarginRight != value)
		{
			base.Raw.Spacing.MarginRight = value;
		}
		return Self;
	}

	public TSelf Margin(StyleLength all)
	{
		return MarginTop(all).MarginRight(all).MarginBottom(all).MarginLeft(all);
	}

	public TSelf Margin(StyleLength vertical, StyleLength horizontal)
	{
		return MarginTop(vertical).MarginBottom(vertical).MarginLeft(horizontal).MarginRight(horizontal);
	}

	public TSelf Margin(StyleLength top, StyleLength right, StyleLength bottom, StyleLength left)
	{
		return MarginTop(top).MarginRight(right).MarginBottom(bottom).MarginLeft(left);
	}

	public TSelf Margin(UiEdges edges)
	{
		return Margin(edges.Top, edges.Right, edges.Bottom, edges.Left);
	}

	public TSelf PaddingTop(StyleLength value)
	{
		if (base.Raw.Spacing.PaddingTop != value)
		{
			base.Raw.Spacing.PaddingTop = value;
		}
		return Self;
	}

	public TSelf PaddingBottom(StyleLength value)
	{
		if (base.Raw.Spacing.PaddingBottom != value)
		{
			base.Raw.Spacing.PaddingBottom = value;
		}
		return Self;
	}

	public TSelf PaddingLeft(StyleLength value)
	{
		if (base.Raw.Spacing.PaddingLeft != value)
		{
			base.Raw.Spacing.PaddingLeft = value;
		}
		return Self;
	}

	public TSelf PaddingRight(StyleLength value)
	{
		if (base.Raw.Spacing.PaddingRight != value)
		{
			base.Raw.Spacing.PaddingRight = value;
		}
		return Self;
	}

	public TSelf Padding(StyleLength all)
	{
		return PaddingTop(all).PaddingRight(all).PaddingBottom(all).PaddingLeft(all);
	}

	public TSelf Padding(StyleLength vertical, StyleLength horizontal)
	{
		return PaddingTop(vertical).PaddingBottom(vertical).PaddingLeft(horizontal).PaddingRight(horizontal);
	}

	public TSelf Padding(StyleLength top, StyleLength right, StyleLength bottom, StyleLength left)
	{
		return PaddingTop(top).PaddingRight(right).PaddingBottom(bottom).PaddingLeft(left);
	}

	public TSelf Padding(UiEdges edges)
	{
		return Padding(edges.Top, edges.Right, edges.Bottom, edges.Left);
	}

	public TSelf Background(Color color)
	{
		return Background(new StyleColor(color));
	}

	public TSelf Background(string hex)
	{
		return Background(UiColor.Hex(hex));
	}

	public TSelf Background(StyleColor color)
	{
		if (base.Raw.Background.Color != color)
		{
			base.Raw.Background.Color = color;
		}
		return Self;
	}

	public TSelf BorderColor(Color color)
	{
		return BorderColor(new StyleColor(color));
	}

	public TSelf BorderColor(string hex)
	{
		return BorderColor(UiColor.Hex(hex));
	}

	public TSelf BorderColor(StyleColor color)
	{
		return BorderTopColor(color).BorderRightColor(color).BorderBottomColor(color).BorderLeftColor(color);
	}

	public TSelf BorderTopColor(StyleColor color)
	{
		if (base.Raw.Border.TopColor != color)
		{
			base.Raw.Border.TopColor = color;
		}
		return Self;
	}

	public TSelf BorderBottomColor(StyleColor color)
	{
		if (base.Raw.Border.BottomColor != color)
		{
			base.Raw.Border.BottomColor = color;
		}
		return Self;
	}

	public TSelf BorderLeftColor(StyleColor color)
	{
		if (base.Raw.Border.LeftColor != color)
		{
			base.Raw.Border.LeftColor = color;
		}
		return Self;
	}

	public TSelf BorderRightColor(StyleColor color)
	{
		if (base.Raw.Border.RightColor != color)
		{
			base.Raw.Border.RightColor = color;
		}
		return Self;
	}

	public TSelf BorderWidth(float width)
	{
		return BorderWidth(new StyleFloat(width));
	}

	public TSelf BorderWidth(StyleFloat width)
	{
		return BorderTopWidth(width).BorderRightWidth(width).BorderBottomWidth(width).BorderLeftWidth(width);
	}

	public TSelf BorderTopWidth(StyleFloat width)
	{
		if (base.Raw.Border.TopWidth != width)
		{
			base.Raw.Border.TopWidth = width;
		}
		return Self;
	}

	public TSelf BorderBottomWidth(StyleFloat width)
	{
		if (base.Raw.Border.BottomWidth != width)
		{
			base.Raw.Border.BottomWidth = width;
		}
		return Self;
	}

	public TSelf BorderLeftWidth(StyleFloat width)
	{
		if (base.Raw.Border.LeftWidth != width)
		{
			base.Raw.Border.LeftWidth = width;
		}
		return Self;
	}

	public TSelf BorderRightWidth(StyleFloat width)
	{
		if (base.Raw.Border.RightWidth != width)
		{
			base.Raw.Border.RightWidth = width;
		}
		return Self;
	}

	public TSelf BorderRadius(StyleLength radius)
	{
		return BorderTopLeftRadius(radius).BorderTopRightRadius(radius).BorderBottomLeftRadius(radius).BorderBottomRightRadius(radius);
	}

	public TSelf BorderRadius(StyleLength topLeft, StyleLength topRight, StyleLength bottomRight, StyleLength bottomLeft)
	{
		return BorderTopLeftRadius(topLeft).BorderTopRightRadius(topRight).BorderBottomRightRadius(bottomRight).BorderBottomLeftRadius(bottomLeft);
	}

	public TSelf BorderTopLeftRadius(StyleLength radius)
	{
		if (base.Raw.Border.TopLeftRadius != radius)
		{
			base.Raw.Border.TopLeftRadius = radius;
		}
		return Self;
	}

	public TSelf BorderTopRightRadius(StyleLength radius)
	{
		if (base.Raw.Border.TopRightRadius != radius)
		{
			base.Raw.Border.TopRightRadius = radius;
		}
		return Self;
	}

	public TSelf BorderBottomLeftRadius(StyleLength radius)
	{
		if (base.Raw.Border.BottomLeftRadius != radius)
		{
			base.Raw.Border.BottomLeftRadius = radius;
		}
		return Self;
	}

	public TSelf BorderBottomRightRadius(StyleLength radius)
	{
		if (base.Raw.Border.BottomRightRadius != radius)
		{
			base.Raw.Border.BottomRightRadius = radius;
		}
		return Self;
	}

	public TSelf Rounded(float px)
	{
		return BorderRadius(px.Px());
	}

	public TSelf Border(float width, Color color, StyleLength? radius = null)
	{
		BorderWidth(width).BorderColor(color);
		if (radius.HasValue)
		{
			BorderRadius(radius.Value);
		}
		return Self;
	}

	public TSelf TransformOrigin(Length x, Length y, float z = 0f)
	{
		return TransformOrigin(new StyleTransformOrigin(new TransformOrigin(x, y, z)));
	}

	public TSelf TransformOrigin(StyleTransformOrigin origin)
	{
		if (base.Raw.Transform.TransformOrigin != origin)
		{
			base.Raw.Transform.TransformOrigin = origin;
		}
		return Self;
	}

	public TSelf Translate(Length x, Length y, float z = 0f)
	{
		return Translate(new StyleTranslate(new Translate(x, y, z)));
	}

	public TSelf Translate(StyleTranslate translate)
	{
		if (base.Raw.Transform.Translate != translate)
		{
			base.Raw.Transform.Translate = translate;
		}
		return Self;
	}

	public TSelf Translate(StyleLength keywordOnly)
	{
		StyleTranslate value = ((keywordOnly.keyword == StyleKeyword.Undefined) ? new StyleTranslate(new Translate(keywordOnly.value, keywordOnly.value, 0f)) : new StyleTranslate(keywordOnly.keyword));
		return Translate(value);
	}

	public TSelf Scale(float uniform)
	{
		return Scale(new Vector2(uniform, uniform));
	}

	public TSelf Scale(float x, float y)
	{
		return Scale(new Vector2(x, y));
	}

	public TSelf Scale(Vector2 scale)
	{
		return Scale(new StyleScale(new Scale(scale)));
	}

	public TSelf Scale(StyleScale scale)
	{
		if (base.Raw.Transform.Scale != scale)
		{
			base.Raw.Transform.Scale = scale;
		}
		return Self;
	}

	public TSelf Rotate(float value, AngleUnit unit = AngleUnit.Degree)
	{
		return Rotate(new StyleRotate(new UnityEngine.UIElements.Rotate(new Angle(value, unit))));
	}

	public TSelf Rotate(StyleRotate rotate)
	{
		if (base.Raw.Transform.Rotate != rotate)
		{
			base.Raw.Transform.Rotate = rotate;
		}
		return Self;
	}

	public TSelf Font(FontType font)
	{
		if (base.Raw.Text.Font != font)
		{
			base.Raw.Text.Font = font;
		}
		return Self;
	}

	public TSelf FontStyle(FontStyle style)
	{
		return FontStyle(new StyleEnum<FontStyle>(style));
	}

	public TSelf FontStyle(StyleEnum<FontStyle> style)
	{
		if (base.Raw.Text.FontStyle != style)
		{
			base.Raw.Text.FontStyle = style;
		}
		return Self;
	}

	public TSelf Bold()
	{
		return FontStyle(UnityEngine.FontStyle.Bold);
	}

	public TSelf Italic()
	{
		return FontStyle(UnityEngine.FontStyle.Italic);
	}

	public TSelf BoldItalic()
	{
		return FontStyle(UnityEngine.FontStyle.BoldAndItalic);
	}

	public TSelf TextAlign(TextAnchor anchor)
	{
		return TextAlign(new StyleEnum<TextAnchor>(anchor));
	}

	public TSelf TextAlign(StyleEnum<TextAnchor> anchor)
	{
		if (base.Raw.Text.Align != anchor)
		{
			base.Raw.Text.Align = anchor;
		}
		return Self;
	}

	public TSelf TextWrap(WhiteSpace wrap)
	{
		return TextWrap(new StyleEnum<WhiteSpace>(wrap));
	}

	public TSelf TextWrap(StyleEnum<WhiteSpace> wrap)
	{
		if (base.Raw.Text.Wrap != wrap)
		{
			base.Raw.Text.Wrap = wrap;
		}
		return Self;
	}

	public TSelf TextOverflow(TextOverflow overflow)
	{
		return TextOverflow(new StyleEnum<TextOverflow>(overflow));
	}

	public TSelf TextOverflow(StyleEnum<TextOverflow> overflow)
	{
		if (base.Raw.Text.Overflow != overflow)
		{
			base.Raw.Text.Overflow = overflow;
		}
		return Self;
	}

	public TSelf FontSize(StyleLength size)
	{
		if (base.Raw.Text.FontSize != size)
		{
			base.Raw.Text.FontSize = size;
		}
		return Self;
	}

	public TSelf FontSize(float px)
	{
		return FontSize(px.Px());
	}

	public TSelf LetterSpacing(StyleLength spacing)
	{
		if (base.Raw.Text.LetterSpacing != spacing)
		{
			base.Raw.Text.LetterSpacing = spacing;
		}
		return Self;
	}

	public TSelf WordSpacing(StyleLength spacing)
	{
		if (base.Raw.Text.WordSpacing != spacing)
		{
			base.Raw.Text.WordSpacing = spacing;
		}
		return Self;
	}

	public TSelf ParagraphSpacing(StyleLength spacing)
	{
		if (base.Raw.Text.ParagraphSpacing != spacing)
		{
			base.Raw.Text.ParagraphSpacing = spacing;
		}
		return Self;
	}

	public TSelf TextColor(Color color)
	{
		return TextColor(new StyleColor(color));
	}

	public TSelf TextColor(string hex)
	{
		return TextColor(UiColor.Hex(hex));
	}

	public TSelf TextColor(StyleColor color)
	{
		if (base.Raw.Text.Color != color)
		{
			base.Raw.Text.Color = color;
		}
		return Self;
	}

	public TSelf TextOutlineColor(Color color)
	{
		return TextOutlineColor(new StyleColor(color));
	}

	public TSelf TextOutlineColor(StyleColor color)
	{
		if (base.Raw.Text.OutlineColor != color)
		{
			base.Raw.Text.OutlineColor = color;
		}
		return Self;
	}

	[Obsolete("DK pomija OutlineWidth w TextData.Serialize/Deserialize.")]
	public TSelf TextOutlineWidth(StyleFloat width)
	{
		if (base.Raw.Text.OutlineWidth != width)
		{
			base.Raw.Text.OutlineWidth = width;
		}
		return Self;
	}

	public TSelf TextShadow(float offsetX, float offsetY, float blurRadius, Color color)
	{
		return TextShadow(new StyleTextShadow(new TextShadow
		{
			offset = new Vector2(offsetX, offsetY),
			blurRadius = blurRadius,
			color = color
		}));
	}

	public TSelf TextShadow(StyleTextShadow shadow)
	{
		if (base.Raw.Text.TextShadow != shadow)
		{
			base.Raw.Text.TextShadow = shadow;
		}
		return Self;
	}
}
