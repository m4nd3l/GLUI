using System.Numerics;

namespace GLUI.ui.images;

public sealed class SpriteSheet {
    public TextureSource source { get; }
    public int columns { get; }
    public int rows { get; }

    public int count => columns * rows;

    public SpriteSheet(TextureSource source, int columns, int rows) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);

        this.source = source;
        this.columns = columns;
        this.rows = rows;
    }

    public TextureRegion getSprite(int column, int row) {
        if (column < 0 || column >= columns)
            throw new ArgumentOutOfRangeException(nameof(column));

        if (row < 0 || row >= rows)
            throw new ArgumentOutOfRangeException(nameof(row));

        return new TextureRegion(source, new Vector4(
            (float) column / columns,
            (float) row / rows,
            (float) (column + 1) / columns,
            (float) (row + 1) / rows
        ));
    }

    public TextureRegion getSprite(int index) {
        if (index < 0 || index >= count)
            throw new ArgumentOutOfRangeException(nameof(index));

        return getSprite(index % columns, index / columns);
    }

    public TextureRegion this[int index]
        => getSprite(index);

    public TextureRegion this[int column, int row]
        => getSprite(column, row);
}
