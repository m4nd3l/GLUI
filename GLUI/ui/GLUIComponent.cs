using GLUI.input;
using GLUI.rendering;
using GLUI.ui.utils;
using Silk.NET.Input;
using Silk.NET.Maths;
using System.Numerics;
using Axis = GLUI.ui.utils.Axis;

namespace GLUI.ui;

public abstract class GLUIComponent : IDisposable {
    public IReadOnlyList<GLUIComponent> childrenList => children.AsReadOnly();
    private List<GLUIComponent> children { get; } = [];
    public Dimensions dimensions {
        get => dimensionsReference;
        set {
            ArgumentNullException.ThrowIfNull(value);

            if (ReferenceEquals(dimensionsReference, value)) return;

            dimensionsReference.changed -= invalidateLayout;
            dimensionsReference = value;
            dimensionsReference.changed += invalidateLayout;

            invalidateLayout();
        }
    }
    public Vector2D<float> absolutePosition { get; private set; }
    public Alignment alignment {
        get => alignmentReference;
        set {
            if (alignmentReference.Equals(value)) return;
            alignmentReference = value; 
            invalidateLayout();
        }
    }
    public Margin margin {
        get => marginReference;
        set {
            if (marginReference.Equals(value)) return;
            marginReference.changed -= invalidateLayout;
            marginReference = value;
            marginReference.changed += invalidateLayout;
            invalidateLayout();
        }
    }
    public float rotation {
        get => rotationReference;
        set {
            if (rotationReference == value) return;
            rotationReference = value;
            invalidateTransform();
        }
    }

    public Vector2D<float> scale {
        get => scaleReference;
        set {
            if (scaleReference == value) return;
            scaleReference = value;
            invalidateTransform();
        }
    }

    public Vector2D<float> pivot {
        get => pivotReference;
        set {
            if (pivotReference == value) return;
            pivotReference = value;
            invalidateTransform();
        }
    }
    public int zIndex {
        get => z;
        set {
            if (z.Equals(value)) return;
            z = value;
            setDirty();
        }
    }
    public Matrix3x2 localTransform {
        get {
            if (!localTransformDirty)
                return cachedLocalTransform;

            Vector2 size = dimensions.size.ToSystem();
            Vector2 position = absolutePosition.ToSystem();

            if (parent != null)
                position -= parent.absolutePosition.ToSystem();

            Vector2 origin = size * pivot.ToSystem();

            cachedLocalTransform =
                Matrix3x2.CreateTranslation(-origin) *
                Matrix3x2.CreateScale(scale.ToSystem()) *
                Matrix3x2.CreateRotation(rotation * MathF.PI / 180f) *
                Matrix3x2.CreateTranslation(origin) *
                Matrix3x2.CreateTranslation(position);

            localTransformDirty = false;

            return cachedLocalTransform;
        }
    }
    public Matrix3x2 worldTransform {
        get {
            if (!worldTransformDirty)
                return cachedWorldTransform;

            cachedWorldTransform = parent == null ? localTransform : localTransform * parent.worldTransform;

            worldTransformDirty = false;

            return cachedWorldTransform;
        }
    }
    public bool disposed { get; private set; }
    internal GLUIComponent? parent { get; private set; }
    internal GLUIFrame? frame { get; private set; }
    protected virtual bool acceptsMouse => true;
    private bool hoveredLast { get; set; }
    private bool pressedHere { get; set; }
    private bool wasDown { get; set; }
    private bool localTransformDirty = true;
    private bool worldTransformDirty = true;
    private bool inverseTransformDirty = true;
    private bool inverseTransformValid;
    private Dimensions dimensionsReference;
    private Alignment alignmentReference;
    private Margin marginReference;
    private float rotationReference = 0f;
    private Vector2D<float> scaleReference = Vector2D<float>.One;
    private Vector2D<float> pivotReference = new(0.5f, 0.5f);
    private int z;
    private Matrix3x2 cachedLocalTransform;
    private Matrix3x2 cachedWorldTransform;
    private Matrix3x2 cachedInverseTransform;

    protected GLUIComponent(
        Dimensions? dimensions = null,
        Alignment? alignment = null,
        Margin? margin = null,
        int zIndex = 0,
        params GLUIComponent[] toAdd) {
        dimensionsReference = dimensions ?? new Dimensions();
        alignmentReference = alignment ?? Alignment.CENTER;
        marginReference = margin ?? new Margin();
        z = zIndex;

        dimensionsReference.changed += invalidateLayout;
        marginReference.changed += invalidateLayout;

        addComponent(toAdd);
    }

    abstract protected void push(GLUIRenderer renderer);
    protected virtual void onClick(Vector2D<float> mousePosition) { }
    protected virtual void onClickHold(Vector2D<float> mousePosition) { }
    protected virtual void onHover(Vector2D<float> mousePosition) { }
    protected virtual void onHoverHold(Vector2D<float> mousePosition) { }
    protected virtual void onHoverExit(Vector2D<float> mousePosition) { }
    protected virtual void beforeUpdate(InputMap? input, double delta, bool alreadyCaptured) { }
    protected virtual void afterUpdate(InputMap? input, double delta, bool alreadyCaptured) { }
    protected virtual void afterInitialization() { }
    protected virtual void disposeResources() { }
    
    public void rotate(float degrees)
        => rotation += degrees;

    public void flip(Axis axis, bool flipped) {
        float value = flipped ? -1f : 1f;

        scale = axis switch {
            Axis.X => new Vector2D<float>(MathF.Abs(scale.X) * value, scale.Y),
            Axis.Y => new Vector2D<float>(scale.X, MathF.Abs(scale.Y) * value),
            _ => scale
        };
    }
    
    public void setDirty() => frame?.owner?.invalidate();
    public void invalidateLayout() {
        invalidateTransform();
        frame?.owner?.invalidateLayout();
    }
    
    public void resize(int width, int height, float parentX = 0, float parentY = 0)
        => resize(new Vector2D<float>(width, height), new Vector2D<float>(parentX, parentY));
    
    public void addComponent(List<GLUIComponent> toAdd) => addComponent(toAdd.ToArray());
    public void addComponent(params GLUIComponent[] toAdd) {
        if (disposed) throw new ObjectDisposedException(nameof(GLUIComponent));
        foreach (GLUIComponent child in toAdd) {
            if (child.disposed || child.parent != null || child.frame != null)
                throw new InvalidOperationException("Component is disposed or already attached.");
            for (GLUIComponent? node = this; node != null; node = node.parent)
                if (ReferenceEquals(node, child)) throw new InvalidOperationException("Circular component hierarchy.");
            child.parent = this;
            child.invalidateTransform();
            child.attachFrame(frame);
            children.Add(child);
        }
        invalidateLayout();
    }
    public void removeComponent(GLUIComponent child) {
        if (!children.Remove(child)) return;
        child.parent = null;
        child.invalidateTransform();
        child.attachFrame(null);
        invalidateLayout();
    }
    
    public Vector2 localToWorld(Vector2 position) 
        => Vector2.Transform(position, worldTransform);
    
    public Vector2 worldToLocal(Vector2 position) {
        if (!tryGetInverseTransform(out var inverse))
            throw new InvalidOperationException(
                "Transformation is not invertible."
            );

        return Vector2.Transform(position, inverse);
    }
    
    public bool tryGetInverseTransform(out Matrix3x2 inverse) {
        if (inverseTransformDirty) {
            inverseTransformValid = Matrix3x2.Invert(
                worldTransform,
                out cachedInverseTransform
            );

            inverseTransformDirty = false;
        }

        inverse = cachedInverseTransform;
        return inverseTransformValid;
    }
    
    public bool isHovered(InputMap? input) {
        if (input == null || disposed)
            return false;

        if (!tryGetInverseTransform(out var inverse))
            return false;

        Vector2 mouse = input.getMousePosition().ToSystem();

        Vector2 localMouse = Vector2.Transform(
            mouse,
            inverse
        );

        var size = dimensions.size;

        return localMouse.X >= 0f &&
               localMouse.X < size.X &&
               localMouse.Y >= 0f &&
               localMouse.Y < size.Y;
    }
    
    public void render(GLUIRenderer renderer) {
        if (disposed) return;

        Matrix3x2 previous = renderer.transform;

        try {
            renderer.transform = worldTransform;
            push(renderer);
            foreach (GLUIComponent child in children.OrderBy(component => component.zIndex).ToArray()) 
                if (child.parent == this) child.render(renderer);
            
        } finally { renderer.transform = previous; }
    }
    
    public void finish(GLUIRenderer renderer) {
        foreach (GLUIComponent child in children.OrderBy(component => component.zIndex).ToArray())
            if (child.parent == this) child.render(renderer);
    }
    
    public bool update(InputMap? input, double delta, bool alreadyCaptured) {
        if (disposed) return alreadyCaptured;
        beforeUpdate(input, delta, alreadyCaptured);
        if (disposed) return alreadyCaptured;
        bool captured = alreadyCaptured;
        var ordered = children.OrderBy(component => component.zIndex).ToArray();
        for (int i = ordered.Length - 1; i >= 0; i--)
            if (ordered[i].parent == this)
                captured |= ordered[i].update(input, delta, captured);

        bool hovered = !captured && acceptsMouse && isHovered(input);
        bool down = input?.isPressed(MouseButton.Left) ?? false;
        if (input != null) {
            var mouse = input.getMousePosition();
            if (hovered && !hoveredLast) onHover(mouse);
            if (!hovered && hoveredLast) onHoverExit(mouse);
            if (hovered) onHoverHold(mouse);
            if (hovered && down && !wasDown) {
                pressedHere = true;
                onClick(mouse);
            }
            if (pressedHere && down && hovered) onClickHold(mouse);
        }
        if (!down) pressedHere = false;
        if (hovered != hoveredLast) setDirty();
        hoveredLast = hovered;
        wasDown = down;
        afterUpdate(input, delta, captured || hovered);
        return captured || hovered;
    }
    
    internal void attachFrame(GLUIFrame? toAttach) {
        frame = toAttach;
        foreach (GLUIComponent child in children) child.attachFrame(frame);
    }

    protected virtual Vector2D<float> calculatePosition(Vector2D<float> origin, Vector2D<float> parentSize, Vector2D<float> size) 
        => origin + alignment.getOffset(dimensions, margin);

    private void resize(Vector2D<float> parentSize, Vector2D<float> parentPosition) {
        dimensions.setLayoutParent(parentSize);

        var size = dimensions.size;

        absolutePosition = calculatePosition(
            parentPosition,
            parentSize,
            size
        );

        localTransformDirty = true;
        worldTransformDirty = true;
        inverseTransformDirty = true;

        foreach (var child in children.ToArray())
            child.resize(size, absolutePosition);

        setDirty();
    }
    
    private void invalidateTransform() {
        localTransformDirty = true;
        invalidateWorldTransform();
        setDirty();
    }

    private void invalidateWorldTransform() {
        worldTransformDirty = true;
        inverseTransformDirty = true;

        foreach (GLUIComponent child in children)
            child.invalidateWorldTransform();
    }
    
    public void Dispose() {
        if (disposed) return;
        disposed = true;
        dimensions.changed -= invalidateLayout;
        margin.changed -= invalidateLayout;
        if (parent != null) parent.removeComponent(this);
        else frame?.removeComponent(this);
        foreach (var child in children.ToArray()) child.Dispose();
        children.Clear();
        disposeResources();
        GC.SuppressFinalize(this);
    }
}
