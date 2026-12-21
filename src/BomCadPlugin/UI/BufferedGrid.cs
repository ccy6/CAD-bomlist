namespace BomCadPlugin.UI;

internal sealed class BufferedGrid : DataGridView
{
    public BufferedGrid() => DoubleBuffered = true;
}
