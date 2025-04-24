using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Markdig;

namespace ToDoTracker.Views
{
    public partial class MarkdownEditorWindow : Window
    {
        private readonly string? _markdownFilePath;
        private FlowDocument? _previewDocument;
        private bool _isModified;

        public MarkdownEditorWindow(string? initialText = null, string? markdownFilePath = null)
        {
            InitializeComponent();
            _markdownFilePath = markdownFilePath;
            _isModified = false;

            if (initialText != null && EditorBox != null)
            {
                EditorBox.Text = initialText;
            }

            if (_markdownFilePath != null)
            {
                Title = $"Markdown Editor - {Path.GetFileName(_markdownFilePath)}";

                // Create directory if it doesn't exist
                var directory = Path.GetDirectoryName(_markdownFilePath);
                if (directory != null)
                {
                    Directory.CreateDirectory(directory);
                }
            }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (_previewDocument == null && PreviewPane != null)
            {
                _previewDocument = PreviewPane;
            }

            if (EditorBox == null || PreviewPane == null) return;

            var markdown = EditorBox.Text;
            var html = Markdown.ToHtml(markdown);
            
            PreviewPane.Blocks.Clear();
            var section = new Section();
            section.Blocks.Add(new Paragraph(new Run(html)));
            PreviewPane.Blocks.Add(section);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_markdownFilePath != null && EditorBox != null)
            {
                File.WriteAllText(_markdownFilePath, EditorBox.Text);
                _isModified = false;
            }
        }

        private void PreviewButton_Click(object sender, RoutedEventArgs e)
        {
            UpdatePreview();
        }

        private void MarkdownEditor_TextChanged(object sender, TextChangedEventArgs e)
        {
            _isModified = true;
            UpdatePreview();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_isModified)
            {
                var result = MessageBox.Show("Do you want to save changes before closing?", 
                    "Save Changes", MessageBoxButton.YesNoCancel);
                
                switch (result)
                {
                    case MessageBoxResult.Yes:
                        SaveButton_Click(this, new RoutedEventArgs());
                        break;
                    case MessageBoxResult.Cancel:
                        e.Cancel = true;
                        break;
                }
            }

            base.OnClosing(e);
        }
    }
}