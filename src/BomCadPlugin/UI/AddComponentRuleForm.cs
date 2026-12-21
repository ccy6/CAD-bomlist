using BomCadPlugin.Core.Models;
using BomCadPlugin.Core.Services;

namespace BomCadPlugin.UI;

internal sealed class AddComponentRuleForm : Form
{
    private readonly Func<string?> _selectBlockName;
    private readonly IReadOnlyList<ProductSystem> _productSystems;
    private readonly ProjectParams _projectParams;
    private readonly ComboBox _systemName = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 220 };
    private readonly TextBox _groupName = new() { Text = "主体构件", Width = 220 };
    private readonly TextBox _componentName = new() { Width = 220 };
    private readonly TextBox _blockName = new() { Width = 220 };
    private readonly ComboBox _unit = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 220 };
    private readonly TextBox _formula = new() { Text = "1", Width = 260 };
    private readonly TextBox _parameterHelp = new()
    {
        ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill, BackColor = SystemColors.Window, AccessibleName = "可用变量和构件引用"
    };
    private Dictionary<string, decimal>? _sampleVariables;
    private readonly Label _preview = new() { AutoSize = true, MaximumSize = new Size(390, 0) };
    private readonly TextBox _note = new() { Multiline = true, Height = 96, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, AccessibleName = "备注" };

    public ComponentRule Rule { get; private set; } = new();

    public AddComponentRuleForm(Func<string?> selectBlockName, IEnumerable<string> systems, ProjectParams projectParams, ComponentRule? initialRule = null)
        : this(selectBlockName, systems.Select(system => new ProductSystem { Name = system }), projectParams, initialRule)
    {
    }

    public AddComponentRuleForm(Func<string?> selectBlockName, IEnumerable<ProductSystem> productSystems, ProjectParams projectParams, ComponentRule? initialRule = null)
    {
        _selectBlockName = selectBlockName;
        _productSystems = productSystems.Select(CloneSystem).ToList();
        _projectParams = projectParams;
        Text = initialRule is null ? "添加构件" : "编辑构件";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(900, 510);
        MinimumSize = new Size(780, 420);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;

        _systemName.Items.AddRange(_productSystems.Select(system => system.Name).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Cast<object>().ToArray());
        _systemName.Text = _systemName.Items.Count > 0 ? _systemName.Items[0]?.ToString() : "默认体系";
        _unit.Items.AddRange(new object[] { "个", "根", "套", "块", "件", "米", "m" });
        _unit.Text = "个";

        if (initialRule is not null)
        {
            Rule = Clone(initialRule);
            _systemName.Text = Rule.SystemName;
            _groupName.Text = Rule.GroupName;
            _componentName.Text = Rule.ComponentName;
            _blockName.Text = Rule.BlockName;
            _unit.Text = Rule.Unit;
            _formula.Text = string.IsNullOrWhiteSpace(Rule.Formula) ? "1" : Rule.Formula;
            _note.Text = Rule.Note;
        }

        var pick = new Button { Text = "从图中选择图块", Width = 128, Height = 28 };
        pick.Click += (_, _) => PickBlockName();

        var clearBlock = new Button { Text = "清空", Width = 56, Height = 28 };
        clearBlock.Click += (_, _) => _blockName.Clear();

        var blockPanel = new TableLayoutPanel { ColumnCount = 3, Dock = DockStyle.Fill, AutoSize = true };
        blockPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        blockPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        blockPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        blockPanel.Controls.Add(_blockName, 0, 0);
        blockPanel.Controls.Add(pick, 1, 0);
        blockPanel.Controls.Add(clearBlock, 2, 0);

        var layout = ProjectParamsForm.FormLayout();
        layout.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, 96);
        layout.Controls.Add(new Label { Text = "所属体系", AutoSize = true }, 0, 0);
        layout.Controls.Add(_systemName, 1, 0);
        layout.Controls.Add(new Label { Text = "构件分组", AutoSize = true }, 0, 1);
        layout.Controls.Add(_groupName, 1, 1);
        layout.Controls.Add(new Label { Text = "构件名称", AutoSize = true }, 0, 2);
        layout.Controls.Add(_componentName, 1, 2);
        layout.Controls.Add(new Label { Text = "图块名", AutoSize = true }, 0, 3);
        layout.Controls.Add(blockPanel, 1, 3);
        layout.Controls.Add(new Label { Text = "单位", AutoSize = true }, 0, 4);
        layout.Controls.Add(_unit, 1, 4);
        layout.Controls.Add(new Label { Text = "计算公式", AutoSize = true }, 0, 5);
        layout.Controls.Add(_formula, 1, 5);
        layout.Controls.Add(new Label { Text = "备注", AutoSize = true }, 0, 6);
        layout.Controls.Add(_note, 1, 6);
        layout.Controls.Add(new Label { Text = "公式预览", AutoSize = true }, 0, 7);
        layout.Controls.Add(_preview, 1, 7);
        foreach (Control field in new Control[] { _systemName, _groupName, _componentName, _blockName, _unit, _formula, _note })
        {
            field.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        }

        // The reference list grows with the library. Give it its own viewport.
        var fields = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        fields.Controls.Add(layout);
        var help = new GroupBox { Text = "可用变量与构件引用", Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(0, 14, 14, 0) };
        help.Controls.Add(_parameterHelp);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        shell.Controls.Add(fields, 0, 0);
        shell.Controls.Add(help, 1, 0);
        var buttons = ProjectParamsForm.ButtonPanel(Save);
        shell.Controls.Add(buttons, 0, 1);
        shell.SetColumnSpan(buttons, 2);
        Controls.Add(shell);
        _systemName.TextChanged += (_, _) => UpdateParameterHelp();
        _formula.TextChanged += (_, _) => UpdatePreview();
        UpdateParameterHelp();
    }

    private void PickBlockName()
    {
        Hide();
        try
        {
            var name = _selectBlockName();
            if (!string.IsNullOrWhiteSpace(name))
            {
                _blockName.Text = name;
                if (string.IsNullOrWhiteSpace(_componentName.Text))
                {
                    _componentName.Text = name;
                }
            }
        }
        finally
        {
            Show();
            Activate();
        }
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_systemName.Text) ||
            string.IsNullOrWhiteSpace(_componentName.Text) ||
            string.IsNullOrWhiteSpace(_formula.Text))
        {
            MessageBox.Show("体系、构件名称和计算公式不能为空。图块名可以为空，用于参数构件。", "规则不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!TryEvaluateFormula(out var error))
        {
            MessageBox.Show(error, "公式不正确", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Rule.SystemName = _systemName.Text.Trim();
        Rule.GroupName = string.IsNullOrWhiteSpace(_groupName.Text) ? "主体构件" : _groupName.Text.Trim();
        Rule.ComponentName = _componentName.Text.Trim();
        Rule.ReferenceCode = ResolveReferenceCode();
        Rule.BlockName = _blockName.Text.Trim();
        Rule.Unit = _unit.Text.Trim();
        Rule.BaseQtyPerBlock = 1;
        Rule.CalculationMode = "Formula";
        Rule.Formula = _formula.Text.Trim();
        Rule.Note = _note.Text.Trim();
        Rule.IsModified = true;
        Rule.UpdatedAt = DateTime.Now;

        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdatePreview()
    {
        TryEvaluateFormula(out var message);
        _preview.Text = message;
    }

    private bool TryEvaluateFormula(out string message)
    {
        try
        {
            var coefficient = Math.Ceiling(new FormulaExpressionEvaluator().Evaluate(_formula.Text, _sampleVariables ??= SampleVariables(_projectParams)));
            message = coefficient.ToString("0.####");
            return true;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return false;
        }
    }

    private Dictionary<string, decimal> SampleVariables(ProjectParams projectParams)
    {
        var variables = new Dictionary<string, decimal>
        {
            ["h"] = 3000,
            ["n"] = 2,
            ["floorheight"] = 3000,
            ["t"] = 200,
            ["wallthickness"] = 200,
            ["count"] = 1
        };

        for (var i = 1; i <= 20; i++)
        {
            variables[$"h{i}"] = 1500;
        }

        foreach (var parameter in projectParams.CustomParameters)
        {
            if (!string.IsNullOrWhiteSpace(parameter.Key))
            {
                variables[NormalizeParameterKey(parameter.Key)] = parameter.Value;
            }
        }

        var system = _productSystems
            .FirstOrDefault(system => string.Equals(system.Name, _systemName.Text, StringComparison.OrdinalIgnoreCase));
        if (system is not null)
        {
            foreach (var parameter in system.Parameters)
            {
                if (!string.IsNullOrWhiteSpace(parameter.Key) && !variables.ContainsKey(NormalizeParameterKey(parameter.Key)))
                {
                    variables[NormalizeParameterKey(parameter.Key)] = parameter.DefaultValue == 0 ? 1 : parameter.DefaultValue;
                }
            }

            foreach (var rule in system.Rules)
            {
                if (string.IsNullOrWhiteSpace(rule.ReferenceCode))
                {
                    continue;
                }

                var referenceCode = rule.ReferenceCode.Trim();
                AddIfMissing(variables, referenceCode, 1);
                AddIfMissing(variables, $"{referenceCode}_raw", 1);
                AddIfMissing(variables, $"{referenceCode}_count", 1);
                AddIfMissing(variables, $"{referenceCode}_qty", 1);
            }
        }

        return variables;
    }

    private static string NormalizeParameterKey(string key) => key.Trim().ToLowerInvariant();

    private static void AddIfMissing(Dictionary<string, decimal> variables, string key, decimal value)
    {
        if (!variables.ContainsKey(key))
        {
            variables.Add(key, value);
        }
    }

    private void UpdateParameterHelp()
    {
        var system = _productSystems
            .FirstOrDefault(system => string.Equals(system.Name, _systemName.Text, StringComparison.OrdinalIgnoreCase));
        var parameters = system?.Parameters ?? new List<SystemParameterDefinition>();
        var componentReferences = system?.Rules
            .Where(rule => !string.IsNullOrWhiteSpace(rule.ReferenceCode))
            .Select(rule => $"{rule.ReferenceCode.Trim()}={rule.ComponentName}")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        var help = SystemParameterDisplayFormatter.FormatFormulaHelp(parameters);
        if (componentReferences.Count > 0)
        {
            help += "\r\n" + string.Join("\r\n", componentReferences);
        }

        _parameterHelp.Text = help;
        _sampleVariables = null;
        UpdatePreview();
    }

    private string ResolveReferenceCode()
    {
        if (!string.IsNullOrWhiteSpace(Rule.ReferenceCode))
        {
            return Rule.ReferenceCode.Trim();
        }

        var system = _productSystems
            .FirstOrDefault(system => string.Equals(system.Name, _systemName.Text, StringComparison.OrdinalIgnoreCase));
        var usedCodes = new HashSet<string>(
            system?.Rules
                .Where(rule => !string.Equals(rule.Id, Rule.Id, StringComparison.OrdinalIgnoreCase))
                .Select(rule => rule.ReferenceCode)
                .Where(code => !string.IsNullOrWhiteSpace(code)) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);

        for (var index = 0; ; index++)
        {
            var code = ToSpreadsheetColumnName(index);
            if (!usedCodes.Contains(code))
            {
                return code;
            }
        }
    }

    private static string ToSpreadsheetColumnName(int zeroBasedIndex)
    {
        var value = zeroBasedIndex + 1;
        var chars = new Stack<char>();
        while (value > 0)
        {
            value--;
            chars.Push((char)('A' + value % 26));
            value /= 26;
        }

        return new string(chars.ToArray());
    }

    private static ComponentRule Clone(ComponentRule rule)
    {
        return new ComponentRule
        {
            Id = rule.Id,
            SystemName = string.IsNullOrWhiteSpace(rule.SystemName) ? "默认体系" : rule.SystemName,
            GroupName = string.IsNullOrWhiteSpace(rule.GroupName) ? "主体构件" : rule.GroupName,
            BlockName = rule.BlockName,
            ComponentName = string.IsNullOrWhiteSpace(rule.ComponentName) ? rule.BlockName : rule.ComponentName,
            ReferenceCode = rule.ReferenceCode,
            Unit = rule.Unit,
            BaseQtyPerBlock = 1,
            CalculationMode = "Formula",
            Formula = string.IsNullOrWhiteSpace(rule.Formula) ? "1" : rule.Formula,
            VerticalRows = rule.VerticalRows,
            Note = rule.Note,
            LibraryVersion = rule.LibraryVersion,
            Source = rule.Source,
            UpdatedAt = rule.UpdatedAt,
            IsModified = rule.IsModified
        };
    }

    private static ProductSystem CloneSystem(ProductSystem system)
    {
        return new ProductSystem
        {
            Id = system.Id,
            Name = string.IsNullOrWhiteSpace(system.Name) ? "默认体系" : system.Name,
            Parameters = system.Parameters.Select(parameter => new SystemParameterDefinition
            {
                Key = parameter.Key,
                Name = parameter.Name,
                Unit = parameter.Unit,
                DefaultValue = parameter.DefaultValue,
                Description = parameter.Description
            }).ToList(),
            Rules = system.Rules.Select(Clone).ToList()
        };
    }
}
