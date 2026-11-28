using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Plugins;

namespace NavisworksElementIdSearch
{
    [Plugin("ElementIdSearch", "MEL", DisplayName = "Element ID Finder", ToolTip = "Find elements by ID")]
    public sealed class ElementIdSearchPlugin : AddInPlugin
    {
        public override int Execute(params string[] parameters)
        {
            Document doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
            {
                MessageBox.Show("افتح نموذجًا في Navisworks أولاً.", "Element ID Finder");
                return 0;
            }

            using (var form = new ElementIdSearchForm(doc))
                form.ShowDialog();
            return 0;
        }
    }

    internal sealed class ElementIdSearchForm : Form
    {
        private readonly Document _document;
        private readonly TextBox _search;
        private readonly DataGridView _grid;
        private readonly Label _status;
        private readonly List<ElementRow> _rows = new List<ElementRow>();

        public ElementIdSearchForm(Document document)
        {
            _document = document;
            Text = "Navisworks Element ID Finder";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterScreen;

            Controls.Add(new Label { Text = "Element ID:", AutoSize = true, Left = 12, Top = 18 });
            _search = new TextBox { Left = 85, Top = 14, Width = 240 };
            Controls.Add(_search);

            var searchButton = new Button { Text = "بحث وتحديد", Left = 335, Top = 12, Width = 130 };
            searchButton.Click += (s, e) => SearchAndSelect();
            Controls.Add(searchButton);

            var loadButton = new Button { Text = "تحميل / تحديث IDs", Left = 475, Top = 12, Width = 150 };
            loadButton.Click += (s, e) => LoadElements();
            Controls.Add(loadButton);

            _status = new Label { Left = 12, Top = 48, Width = 850, Height = 22, Text = "اضغط تحميل لقراءة العناصر من النموذج." };
            Controls.Add(_status);

            _grid = new DataGridView
            {
                Left = 12,
                Top = 76,
                Width = 850,
                Height = 470,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false
            };
            _grid.Columns.Add("ID", "Element ID");
            _grid.Columns.Add("Name", "اسم العنصر");
            _grid.Columns.Add("Model", "النموذج");
            Controls.Add(_grid);
        }

        private void LoadElements()
        {
            _rows.Clear();
            _grid.Rows.Clear();
            UseWaitCursor = true;
            _status.Text = "جارٍ قراءة العناصر...";

            try
            {
                foreach (Model model in _document.Models)
                {
                    if (model.RootItem == null) continue;

                    foreach (ModelItem item in model.RootItem.DescendantsAndSelf)
                    {
                        string id = GetElementId(item);
                        if (string.IsNullOrWhiteSpace(id)) continue;

                        var row = new ElementRow
                        {
                            Id = id.Trim(),
                            Name = item.DisplayName ?? "",
                            Model = model.DisplayName ?? "",
                            Item = item
                        };
                        _rows.Add(row);
                        _grid.Rows.Add(row.Id, row.Name, row.Model);
                    }
                }
                _status.Text = "تم تحميل " + _rows.Count + " عنصرًا يحمل ID.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Element ID Finder", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { UseWaitCursor = false; }
        }

        private void SearchAndSelect()
        {
            string target = _search.Text.Trim();
            if (target.Length == 0)
            {
                MessageBox.Show("اكتب Element ID للبحث.", "Element ID Finder");
                return;
            }

            if (_rows.Count == 0) LoadElements();

            var matches = _rows
                .Where(x => string.Equals(x.Id, target, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _grid.ClearSelection();
            var selection = new ModelItemCollection();

            foreach (ElementRow row in matches)
            {
                selection.Add(row.Item);
                int index = _rows.IndexOf(row);
                if (index >= 0 && index < _grid.Rows.Count)
                    _grid.Rows[index].Selected = true;
            }

            if (matches.Count == 0)
            {
                _status.Text = "لم يتم العثور على " + target;
                MessageBox.Show("لم يتم العثور على عنصر بهذه القيمة.", "Element ID Finder");
                return;
            }

            _document.CurrentSelection.CopyFrom(selection);
            _status.Text = "تم تحديد " + matches.Count + " عنصرًا.";
        }

        private static string GetElementId(ModelItem item)
        {
            string fallback = null;

            foreach (PropertyCategory category in item.PropertyCategories)
            foreach (DataProperty property in category.Properties)
            {
                string name = property.DisplayName ?? "";
                bool elementId = name.IndexOf("element", StringComparison.OrdinalIgnoreCase) >= 0
                    && name.IndexOf("id", StringComparison.OrdinalIgnoreCase) >= 0;
                bool exactId = string.Equals(name.Trim(), "ID", StringComparison.OrdinalIgnoreCase);

                if (!elementId && !exactId) continue;

                string value = property.Value.ToDisplayString();
                if (string.IsNullOrWhiteSpace(value)) continue;

                if (elementId) return value;
                if (fallback == null) fallback = value;
            }

            return fallback;
        }

        private sealed class ElementRow
        {
            public string Id;
            public string Name;
            public string Model;
            public ModelItem Item;
        }
    }
}
