using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AvaloniaEdit.AvaloniaMocks;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using NUnit.Framework;
using Assert = NUnit.Framework.Legacy.ClassicAssert;

namespace AvaloniaEdit.Tests.Editing
{
    [TestFixture]
    public class SelectionMouseHandlerTests
    {
        // Sample text without newline at the end.
        private const string SampleText = "print(111)\nprint(222)\nprint(333)";

        private static (TextEditor Editor, Window Window) CreateEditorWindow(
            string text, bool allowScrollBelowDocument = false)
        {
            UnitTestApplication.InitializeStyles();

            var editor = new TextEditor
            {
                Text = text,
                FontSize = 14,
                Options = { AllowScrollBelowDocument = allowScrollBelowDocument }
            };

            var window = new Window
            {
                Width = 500,
                Height = 360,
                Content = editor
            };

            window.Show();

            return (editor, window);
        }

        [AvaloniaTest]
        public void Dragging_Below_Document_Should_Select_To_End_Of_Last_Line()
        {
            AssertDragBelowDocumentSelectsAll(allowScrollBelowDocument: false);
        }

        [AvaloniaTest]
        public void Dragging_Below_Document_With_AllowScrollBelowDocument_Should_Select_To_End_Of_Last_Line()
        {
            AssertDragBelowDocumentSelectsAll(allowScrollBelowDocument: true);
        }

        private static void AssertDragBelowDocumentSelectsAll(bool allowScrollBelowDocument)
        {
            var (editor, window) = CreateEditorWindow(SampleText, allowScrollBelowDocument);

            var textView = editor.TextArea.TextView;
            var start = textView.TranslatePoint(new Point(1, textView.DefaultLineHeight / 2), window);
            var end = textView.TranslatePoint(new Point(1, textView.DocumentHeight + 30), window);

            Assert.IsTrue(start.HasValue);
            Assert.IsTrue(end.HasValue);

            window.MouseDown(start!.Value, MouseButton.Left);
            window.MouseMove(end!.Value, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end.Value, MouseButton.Left);

            Assert.AreEqual(0, editor.SelectionStart);
            Assert.AreEqual(SampleText.Length, editor.SelectionLength);
            Assert.AreEqual(SampleText, editor.SelectedText);
        }

        [AvaloniaTest]
        public void Dragging_Onto_Last_Line_Left_Edge_Should_Not_Select_Last_Line()
        {
            var (editor, window) = CreateEditorWindow(SampleText);

            var textView = editor.TextArea.TextView;
            var start = textView.TranslatePoint(new Point(1, textView.DefaultLineHeight / 2), window);
            var lastLineStart = textView.TranslatePoint(new Point(1, textView.DocumentHeight - textView.DefaultLineHeight / 2), window);

            Assert.IsTrue(start.HasValue);
            Assert.IsTrue(lastLineStart.HasValue);

            window.MouseDown(start!.Value, MouseButton.Left);
            window.MouseMove(lastLineStart!.Value, RawInputModifiers.LeftMouseButton);
            window.MouseUp(lastLineStart.Value, MouseButton.Left);

            Assert.AreEqual("print(111)\nprint(222)\n", editor.SelectedText);
        }

        [AvaloniaTest]
        public void Dragging_Below_Document_Then_Back_Onto_Last_Line_Should_Shrink_Selection()
        {
            var (editor, window) = CreateEditorWindow(SampleText);

            var textView = editor.TextArea.TextView;
            var start = textView.TranslatePoint(new Point(1, textView.DefaultLineHeight / 2), window);
            var belowDocument = textView.TranslatePoint(new Point(1, textView.DocumentHeight + 30), window);
            var lastLineStart = textView.TranslatePoint(new Point(1, textView.DocumentHeight - textView.DefaultLineHeight / 2), window);

            Assert.IsTrue(start.HasValue);
            Assert.IsTrue(belowDocument.HasValue);
            Assert.IsTrue(lastLineStart.HasValue);

            window.MouseDown(start!.Value, MouseButton.Left);
            window.MouseMove(belowDocument!.Value, RawInputModifiers.LeftMouseButton);

            Assert.AreEqual(0, editor.SelectionStart);
            Assert.AreEqual(SampleText, editor.SelectedText);

            window.MouseMove(lastLineStart!.Value, RawInputModifiers.LeftMouseButton);
            window.MouseUp(lastLineStart.Value, MouseButton.Left);

            Assert.AreEqual("print(111)\nprint(222)\n", editor.SelectedText);
        }

        [AvaloniaTest]
        public void Clicking_Below_Document_Should_Place_Caret_At_End_Of_Document()
        {
            var (editor, window) = CreateEditorWindow(SampleText);

            var textView = editor.TextArea.TextView;
            var belowDocument = textView.TranslatePoint(new Point(1, textView.DocumentHeight + 30), window);

            Assert.IsTrue(belowDocument.HasValue);

            window.MouseDown(belowDocument!.Value, MouseButton.Left);
            window.MouseUp(belowDocument.Value, MouseButton.Left);

            Assert.AreEqual(SampleText.Length, editor.CaretOffset);
            Assert.AreEqual(0, editor.SelectionLength);
        }

        [AvaloniaTest]
        public void Dragging_Below_Document_With_Rectangular_Selection_Should_Keep_Column()
        {
            var (editor, window) = CreateEditorWindow(SampleText);

            var textView = editor.TextArea.TextView;
            var boxSelectionModifier = HotkeyConfiguration.BoxSelectionModifiers == KeyModifiers.Control
                                           ? RawInputModifiers.Control
                                           : RawInputModifiers.Alt;

            // Note: visualColumn here is 0-based.
            var visualLine1 = textView.GetVisualLine(1);
            var xColumn2 = visualLine1.GetVisualPosition(2, VisualYPosition.LineMiddle).X;
            var xColumn5 = visualLine1.GetVisualPosition(5, VisualYPosition.LineMiddle).X;

            var start = textView.TranslatePoint(new Point(xColumn2, textView.DefaultLineHeight / 2), window);
            var end = textView.TranslatePoint(new Point(xColumn5, textView.DocumentHeight + 30), window);

            Assert.IsTrue(start.HasValue);
            Assert.IsTrue(end.HasValue);

            window.MouseDown(start!.Value, MouseButton.Left, boxSelectionModifier);
            window.MouseMove(end!.Value, RawInputModifiers.LeftMouseButton | boxSelectionModifier);
            window.MouseUp(end.Value, MouseButton.Left, boxSelectionModifier);

            // Note: Line/Column here are 1-based.
            var selection = editor.TextArea.Selection;
            Assert.IsInstanceOf<RectangleSelection>(selection);
            Assert.AreEqual(3, selection.EndPosition.Line);
            Assert.AreEqual(6, selection.EndPosition.Column);
        }
    }
}
