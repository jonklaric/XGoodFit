namespace WpfCompat.Media.Media3D;

/// <summary>
/// WPF's <c>System.Windows.Media.Media3D.Point3D</c>: a point with X, Y and Z coordinates.
/// </summary>
/// <remarks>
/// Avalonia has no 3D points. Upstream's RMC-BestFit uses WPF's as plot data, an area series reading
/// its X, Y and Z (the second Y) through data field names.
/// </remarks>
/// <param name="X">The X coordinate.</param>
/// <param name="Y">The Y coordinate.</param>
/// <param name="Z">The Z coordinate.</param>
public record struct Point3D(double X, double Y, double Z);
