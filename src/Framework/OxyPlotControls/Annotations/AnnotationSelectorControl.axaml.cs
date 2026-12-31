using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using OxyPlot;
using OxyPlot.Wpf;
using WpfCompat.Input;

namespace OxyPlotControls
{
    /// <summary>
    /// A user control that provides a selector and editor for OxyPlot annotations.
    /// Allows users to select an annotation from a dropdown, add new annotations, and edit their properties.
    /// </summary>
    /// <remarks>
    /// <para>
    /// XGoodFit port: the dependency properties are Avalonia styled properties and their change callbacks
    /// class handlers; the style properties are <see cref="ControlTheme"/>s. The add items' Preview mouse
    /// handlers are WpfCompat's, their italic style Avalonia's <see cref="FontStyle"/>, and the visual tree
    /// Avalonia's.
    /// </para>
    /// <para>
    /// Avalonia's ComboBox has no IsSynchronizedWithCurrentItem, with which WPF's selects the
    /// collection's current item, the first annotation, when the plot's annotations become its items:
    /// <see cref="InitializePlot"/> selects it.
    /// </para>
    /// </remarks>
    public partial class AnnotationSelectorControl : UserControl
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AnnotationSelectorControl"/> class.
        /// </summary>
        public AnnotationSelectorControl()
        {
            InitializeComponent();
            SetDefaultComboboxStyle();

        }

        #endregion



        /// <summary>
        /// Identifies the <see cref="Plot"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<Plot> PlotProperty = AvaloniaProperty.Register<AnnotationSelectorControl, Plot>(nameof(Plot), null!);

        /// <summary>
        /// Gets or sets the OxyPlot Plot control that contains the annotations.
        /// </summary>
        public Plot Plot
        {
            get { return (Plot)GetValue(PlotProperty); }
            set { SetValue(PlotProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="SelectedAnnotation"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<Annotation> SelectedAnnotationProperty = AvaloniaProperty.Register<AnnotationSelectorControl, Annotation>(nameof(SelectedAnnotation), null!);

        /// <summary>
        /// Gets or sets the currently selected annotation.
        /// </summary>
        public Annotation SelectedAnnotation
        {
            get { return (Annotation)GetValue(SelectedAnnotationProperty); }
            set { SetValue(SelectedAnnotationProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ExpanderStyle"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> ExpanderStyleProperty = AvaloniaProperty.Register<AnnotationSelectorControl, ControlTheme>(nameof(ExpanderStyle), null!);

        /// <summary>
        /// Gets or sets the style for expander controls.
        /// </summary>
        public ControlTheme ExpanderStyle
        {
            get { return (ControlTheme)GetValue(ExpanderStyleProperty); }
            set { SetValue(ExpanderStyleProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ComboBoxStyle"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> ComboBoxStyleProperty = AvaloniaProperty.Register<AnnotationSelectorControl, ControlTheme>(nameof(ComboBoxStyle), null!);

        /// <summary>
        /// Gets or sets the style for combo box controls.
        /// </summary>
        public ControlTheme ComboBoxStyle
        {
            get { return (ControlTheme)GetValue(ComboBoxStyleProperty); }
            set { SetValue(ComboBoxStyleProperty, value); }
        }

        /// <summary>
        /// Sets the default combobox style from resources.
        /// </summary>
        private void SetDefaultComboboxStyle()
        {
            ComboBoxStyle = (ControlTheme)this.FindResource("CleanComboBoxStyle")!;
        }

        static AnnotationSelectorControl()
        {
            // XGoodFit port: the property-changed callbacks of upstream's metadata.
            PlotProperty.Changed.AddClassHandler<AnnotationSelectorControl>(InitializePlot);
        }

        /// <summary>
        /// Handles changes to the Plot property and initializes the annotation selector with custom annotation options.
        /// </summary>
        /// <param name="d">The dependency object that changed.</param>
        /// <param name="e">Event args containing the old and new values.</param>
        private static void InitializePlot(AvaloniaObject d, AvaloniaPropertyChangedEventArgs e)
        {
            if (d == null) return;
            if (d.GetType() != typeof(AnnotationSelectorControl)) return;
            var thisControl = (AnnotationSelectorControl)d;

            thisControl.AnnotationPropertyControlComboBox.ItemsSource = null;
            if (e.NewValue == null) return;
            if (e.NewValue.GetType() != typeof(Plot)) return;
            var newPlot = (Plot)e.NewValue;

            thisControl.AnnotationPropertyControlComboBox.ItemsSource = newPlot.Annotations;
            // XGoodFit port: after ItemsSource, so the box has seen a removal before the handler selects.
            thisControl.AddHandlers();
            // XGoodFit port: WPF's IsSynchronizedWithCurrentItem selects the current (first) item.
            if (newPlot.Annotations.Count > 0) thisControl.AnnotationPropertyControlComboBox.SelectedIndex = 0;

            thisControl.AnnotationPropertyControlComboBox.ApplyTemplate();
            var cntrl = FindElementByName<ItemsControl>(thisControl.AnnotationPropertyControlComboBox, "SpecialOptions");

            if (cntrl != null && cntrl.Items.Count == 0)
            {
                cntrl.Items.Add(new Separator());

                // Add arrow annotation
                var addArrow = new ComboBoxItem { Content = "Add Arrow Annotation", FontStyle = FontStyle.Italic };
                addArrow.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newArrow = new ArrowAnnotation { Text = "Arrow Annotation" };
                    thisControl.Plot.Annotations.Add(newArrow);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotCenter;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotCenter = newArrow.InternalAnnotation.InverseTransform(plotArea.Center);
                    double xShift = plotArea.Center.X + Math.Abs(plotArea.Right - plotArea.Left) * 0.1;
                    var centerXShifted = newArrow.InternalAnnotation.InverseTransform(new ScreenPoint(xShift, plotArea.Center.Y));

                    newArrow.StartPoint = centerXShifted;
                    newArrow.EndPoint = plotCenter;
                });
                cntrl.Items.Add(addArrow);

                // Add text annotation
                var addText = new ComboBoxItem { Content = "Add Text Annotation", FontStyle = FontStyle.Italic };
                addText.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newText = new TextAnnotation { Text = "Text Annotation", StrokeThickness = 0 };
                    thisControl.Plot.Annotations.Add(newText);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();
                    newText.TextPosition = newText.InternalAnnotation.InverseTransform(thisControl.Plot.ActualModel.PlotArea.Center);
                });
                cntrl.Items.Add(addText);

                // Add line annotation
                var addLine = new ComboBoxItem { Content = "Add Line Annotation", FontStyle = FontStyle.Italic };
                addLine.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newLine = new LineAnnotation { Text = "Line Annotation" };
                    thisControl.Plot.Annotations.Add(newLine);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotLL, plotUR, plotCenter;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotLL = newLine.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Left, plotArea.Bottom));
                    plotUR = newLine.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Right, plotArea.Top));
                    plotCenter = newLine.InternalAnnotation.InverseTransform(plotArea.Center);

                    newLine.X = plotCenter.X;
                    newLine.Y = plotCenter.Y;
                    newLine.Type = OxyPlot.Annotations.LineAnnotationType.LinearEquation;
                    newLine.Intercept = plotCenter.Y;
                    newLine.Slope = (plotUR.Y - plotLL.Y) / (plotUR.X - plotLL.X);
                });
                cntrl.Items.Add(addLine);

                // Add rectangle annotation
                var addRect = new ComboBoxItem { Content = "Add Rectangle Annotation", FontStyle = FontStyle.Italic };
                addRect.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newRect = new RectangleAnnotation { Text = "Rectangle Annotation" };
                    thisControl.Plot.Annotations.Add(newRect);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotLL, plotUR, plotCenter;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotLL = newRect.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Left, plotArea.Bottom));
                    plotUR = newRect.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Right, plotArea.Top));
                    plotCenter = newRect.InternalAnnotation.InverseTransform(thisControl.Plot.ActualModel.PlotArea.Center);
                    double centerXShift = Math.Abs((plotUR.X - plotLL.X) * 0.1);
                    double centerYShift = Math.Abs((plotUR.Y - plotLL.Y) * 0.1);

                    newRect.MinimumX = plotCenter.X - centerXShift;
                    newRect.MaximumX = plotCenter.X + centerXShift;
                    newRect.MinimumY = plotCenter.Y - centerYShift;
                    newRect.MaximumY = plotCenter.Y + centerYShift;
                });
                cntrl.Items.Add(addRect);

                // Add ellipse annotation
                var addEllipse = new ComboBoxItem { Content = "Add Ellipse Annotation", FontStyle = FontStyle.Italic };
                addEllipse.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newEllipse = new EllipseAnnotation { Text = "Ellipse Annotation" };
                    thisControl.Plot.Annotations.Add(newEllipse);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotLL, plotUR, plotCenter;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotLL = newEllipse.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Left, plotArea.Bottom));
                    plotUR = newEllipse.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Right, plotArea.Top));
                    plotCenter = newEllipse.InternalAnnotation.InverseTransform(thisControl.Plot.ActualModel.PlotArea.Center);
                    double centerXShift = Math.Abs((plotUR.X - plotLL.X) * 0.1);
                    double centerYShift = Math.Abs((plotUR.Y - plotLL.Y) * 0.1);

                    newEllipse.MinimumX = plotCenter.X - centerXShift;
                    newEllipse.MaximumX = plotCenter.X + centerXShift;
                    newEllipse.MinimumY = plotCenter.Y - centerYShift;
                    newEllipse.MaximumY = plotCenter.Y + centerYShift;
                });
                cntrl.Items.Add(addEllipse);

                // Add point annotation
                var addPoint = new ComboBoxItem { Content = "Add Point Annotation", FontStyle = FontStyle.Italic };
                addPoint.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newPoint = new PointAnnotation { Text = "Point Annotation", Size = 5 };
                    thisControl.Plot.Annotations.Add(newPoint);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    var plotCenter = newPoint.InternalAnnotation.InverseTransform(thisControl.Plot.ActualModel.PlotArea.Center);
                    newPoint.X = plotCenter.X;
                    newPoint.Y = plotCenter.Y;
                });
                cntrl.Items.Add(addPoint);

                // Add polygon annotation
                var addPolygon = new ComboBoxItem { Content = "Add Polygon Annotation", FontStyle = FontStyle.Italic };
                addPolygon.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newPolygon = new PolygonAnnotation { Text = "Polygon Annotation", Points = new System.Collections.Generic.List<DataPoint>() };
                    thisControl.Plot.Annotations.Add(newPolygon);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotLL, plotUR;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotArea = plotArea.Inflate(plotArea.Width * -0.25, plotArea.Height * -0.25);
                    plotLL = newPolygon.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Left, plotArea.Bottom));
                    plotUR = newPolygon.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Right, plotArea.Top));

                    newPolygon.Points.Add(plotLL);
                    newPolygon.Points.Add(new DataPoint(plotLL.X, plotUR.Y));
                    newPolygon.Points.Add(plotUR);
                    newPolygon.Points.Add(new DataPoint(plotUR.X, plotLL.Y));
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                });
                cntrl.Items.Add(addPolygon);

                // Add polyline annotation
                var addPolyline = new ComboBoxItem { Content = "Add Polyline Annotation", FontStyle = FontStyle.Italic };
                addPolyline.AddPreviewMouseLeftButtonUpHandler((s, args) =>
                {
                    var newPolyline = new PolylineAnnotation { Text = "Polyline Annotation", Points = new System.Collections.Generic.List<DataPoint>() };
                    thisControl.Plot.Annotations.Add(newPolyline);
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                    thisControl.AnnotationPropertyControlComboBox.SelectedItem = thisControl.Plot.Annotations[thisControl.Plot.Annotations.Count - 1];
                    thisControl.AnnotationPropertyControlComboBox.IsDropDownOpen = false;
                    thisControl.AnnotationPropertiesControl.Focus();

                    DataPoint plotLL, plotUR, plotCenter;
                    OxyRect plotArea = thisControl.Plot.ActualModel.PlotArea;
                    plotArea = plotArea.Inflate(plotArea.Width * -0.25, plotArea.Height * -0.25);
                    plotLL = newPolyline.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Left, plotArea.Bottom));
                    plotUR = newPolyline.InternalAnnotation.InverseTransform(new ScreenPoint(plotArea.Right, plotArea.Top));
                    plotCenter = newPolyline.InternalAnnotation.InverseTransform(thisControl.Plot.ActualModel.PlotArea.Center);

                    newPolyline.Points.Add(new DataPoint(plotCenter.X - plotLL.X, plotLL.Y));
                    newPolyline.Points.Add(new DataPoint(plotCenter.X + plotUR.X, plotUR.Y));
                    thisControl.Plot.ActualModel.InvalidatePlot(false);
                });
                cntrl.Items.Add(addPolyline);
            }
        }

        /// <summary>
        /// Add required handlers.
        /// </summary>
        private void AddHandlers()
        {
            Plot.Annotations.CollectionChanged -= Annotation_CollectionChanged;
            Plot.Annotations.CollectionChanged += Annotation_CollectionChanged;
        }

        /// <summary>
        /// When a new annotation is added or removed externally, update the control.
        /// </summary>
        private void Annotation_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // New item was added.
            if (e.NewItems != null)
            {
                foreach (var newItem in e.NewItems)
                {
                    AnnotationPropertyControlComboBox.SelectedItem = newItem;
                    var textualAnnotation = newItem as TextualAnnotation;
                    if (textualAnnotation != null)
                    {
                        AnnotationPropertiesControl.Annotation = textualAnnotation;
                    }
                }
            }

            // Item was removed.
            if (e.OldItems != null)
            {
                if (Plot != null && Plot.Annotations.Count == 0)
                {
                    AnnotationPropertiesControl.HideExpanders();
                }
                else
                {
                    AnnotationPropertyControlComboBox.SelectedIndex = 0;
                }
            }
        }

        /// <summary>
        /// On selection changed, make sure selection is an annotation.
        /// </summary>
        private void AnnotationPropertyControlComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Early exit if nothing is selected.
            if (AnnotationPropertyControlComboBox.SelectedItem == null) return;

            var annotationToSelect = AnnotationPropertyControlComboBox.SelectedItem as TextualAnnotation;
            if (annotationToSelect == null) return;
            AnnotationPropertiesControl.Annotation = annotationToSelect;
        }

        /// <summary>
        /// Delete the selected annotation.
        /// </summary>
        private void DeleteAnnotationButton_Click(object sender, RoutedEventArgs e)
        {
            if (AnnotationPropertyControlComboBox.SelectedItem == null) return;
            if (Plot == null) return;
            if (sender == null) return;
            if (sender.GetType() != typeof(Button)) return;
            var btn = (Button)sender;
            if (btn.DataContext == null) return;

            var annotationToDelete = btn.DataContext as Annotation;
            if (annotationToDelete == null) return;

            // Delete Annotation
            Plot.Annotations.Remove(annotationToDelete);
            Plot.InvalidatePlot(false);

            if (Plot.Annotations.Count == 0) AnnotationPropertyControlComboBox.IsDropDownOpen = false;
        }


        /// <summary>
        /// Finds a child element of the specified type and name in the visual tree.
        /// </summary>
        /// <typeparam name="T">The type of element to find.</typeparam>
        /// <param name="parent">The parent element to search from.</param>
        /// <param name="name">The name of the element to find.</param>
        /// <returns>The found element, or null if not found.</returns>
        private static T? FindElementByName<T>(Visual? parent, string name) where T : Control
        {
            if (parent == null) return null;

            // XGoodFit port: Avalonia's visual tree. As in WPF, a popup's content isn't one of its visual
            // children, so the search doesn't reach it.
            foreach (var child in parent.GetVisualChildren())
            {
                if (child is T typedChild && typedChild.Name == name)
                {
                    return typedChild;
                }

                var result = FindElementByName<T>(child, name);
                if (result != null) return result;
            }

            return null;
        }
    }
}
