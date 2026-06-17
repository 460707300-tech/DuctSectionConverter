using System;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.UI;
using DuctSectionConverter.Views;

namespace DuctSectionConverter
{
    [Transaction(TransactionMode.Manual)]
    public class DuctConvert : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var uiApp = commandData.Application;
            var uidoc = uiApp.ActiveUIDocument;
            var doc = uidoc.Document;

            // Step 1: Check pre-selection
            var duct = GetSelectedRectangularDuct(uidoc);

            // Step 2: If no duct pre-selected, prompt to pick one
            if (duct == null)
            {
                TaskDialog.Show("风管等截面转换", "请选择一段矩形风管。");

                try
                {
                    var reference = uidoc.Selection.PickObject(
                        Autodesk.Revit.UI.Selection.ObjectType.Element,
                        new DuctSelectionFilter(),
                        "请选择一段矩形风管");

                    if (reference != null)
                        duct = doc.GetElement(reference.ElementId) as Duct;
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return Result.Cancelled;
                }
            }

            // Step 3: Validate it's a rectangular duct
            if (duct == null)
                return Result.Cancelled;

            if (!IsRectangularDuct(duct))
            {
                TaskDialog.Show("风管等截面转换", "仅支持矩形风管，请重新选择。");
                return Result.Cancelled;
            }

            // Step 4: Read width and height
            var widthParam = duct.get_Parameter(BuiltInParameter.RBS_CURVE_WIDTH_PARAM);
            var heightParam = duct.get_Parameter(BuiltInParameter.RBS_CURVE_HEIGHT_PARAM);

            if (widthParam == null || heightParam == null)
            {
                TaskDialog.Show("风管等截面转换", "无法读取风管尺寸参数。");
                return Result.Failed;
            }

            var width = (int)Math.Round(
                UnitUtils.ConvertFromInternalUnits(widthParam.AsDouble(), UnitTypeId.Millimeters));
            var height = (int)Math.Round(
                UnitUtils.ConvertFromInternalUnits(heightParam.AsDouble(), UnitTypeId.Millimeters));

            // Step 5: Show the main window
            var window = new MainWindow(uiApp, duct.Id, width, height);
            window.ShowDialog();

            return Result.Succeeded;
        }

        private static Duct GetSelectedRectangularDuct(UIDocument uidoc)
        {
            var selectedIds = uidoc.Selection.GetElementIds();
            if (selectedIds.Count != 1)
                return null;

            var element = uidoc.Document.GetElement(selectedIds.First());
            if (element is Duct duct && IsRectangularDuct(duct))
                return duct;

            return null;
        }

        private static bool IsRectangularDuct(Duct duct)
        {
            var shape = duct.DuctType?.Shape;
            return shape == ConnectorProfileType.Rectangular;
        }
    }

    public class DuctSelectionFilter : Autodesk.Revit.UI.Selection.ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is Duct duct)
            {
                return duct.DuctType?.Shape == ConnectorProfileType.Rectangular;
            }
            return false;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return true;
        }
    }
}
