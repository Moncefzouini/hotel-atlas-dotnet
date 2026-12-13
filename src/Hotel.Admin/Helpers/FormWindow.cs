// ============================================================================================
//  Fichier      : Hotel.Admin/Helpers/FormWindow.cs
//  Responsable  : Houssam
//  Rôle         : Fenêtre de formulaire générique : on décrit les champs, elle construit l'écran.
//  À retenir    : Utilisée pour ajouter/modifier clients, chambres, types, employés... sans écrire un XAML par formulaire.
// ============================================================================================
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace Hotel.Admin.Helpers;

public enum FieldKind { Text, MultiLine, Int, Decimal, Date, Check, Combo, Password, ReadOnly }

/// <param name="Path">Chemin de binding sur l'objet édité (ex : "FirstName" ou "User.Email").</param>
public record FormField(string Label, string Path, FieldKind Kind = FieldKind.Text, IEnumerable? Items = null,
    string? DisplayPath = null, string? ValuePath = null);

/// <summary>
/// Fenêtre de formulaire générique construite à partir d'une liste de champs.
/// Valide les conversions (nombres, dates) puis les DataAnnotations de l'objet indiqué.
/// </summary>
public class FormWindow : Window
{
    private readonly object _target;
    private readonly object _validateObject;
    private readonly Func<string?>? _extraValidation;
    private readonly Dictionary<string, PasswordBox> _passwords = new();
    private readonly List<FrameworkElement> _inputs = new();
    private readonly TextBlock _error;

    public FormWindow(string title, object target, IEnumerable<FormField> fields,
        object? validateObject = null, Func<string?>? extraValidation = null)
    {
        _target = target;
        _validateObject = validateObject ?? target;
        _extraValidation = extraValidation;
        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow;
        Background = (Brush)Application.Current.Resources["Surface"];

        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.Resources["PageTitle"] });

        var grid = new Grid { DataContext = target };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var row = 0;
        foreach (var f in fields)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var label = new TextBlock { Text = f.Label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 8, 4) };
            Grid.SetRow(label, row);
            grid.Children.Add(label);
            var input = CreateInput(f);
            input.Margin = new Thickness(0, 4, 0, 4);
            Grid.SetRow(input, row); Grid.SetColumn(input, 1);
            grid.Children.Add(input);
            _inputs.Add(input);
            row++;
        }
        root.Children.Add(grid);

        _error = new TextBlock { Foreground = (Brush)Application.Current.Resources["Danger"], TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        root.Children.Add(_error);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var cancel = new Button { Content = "Annuler", IsCancel = true, MinWidth = 90 };
        var ok = new Button { Content = "Enregistrer", IsDefault = true, MinWidth = 110, Style = (Style)Application.Current.Resources["Primary"], Margin = new Thickness(0) };
        ok.Click += OnOk;
        buttons.Children.Add(cancel); buttons.Children.Add(ok);
        root.Children.Add(buttons);
        Content = root;
        Loaded += (_, _) => _inputs.FirstOrDefault(i => i.IsEnabled && i is not CheckBox)?.Focus();
    }

    /// <summary>Mot de passe saisi pour un champ de type Password.</summary>
    public string GetPassword(string path) => _passwords.TryGetValue(path, out var p) ? p.Password : "";

    private FrameworkElement CreateInput(FormField f)
    {
        Binding B() => new(f.Path)
        {
            Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            ValidatesOnExceptions = true, NotifyOnValidationError = true,
            TargetNullValue = ""
        };
        switch (f.Kind)
        {
            case FieldKind.MultiLine:
                var ml = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 70, VerticalContentAlignment = VerticalAlignment.Top };
                ml.SetBinding(TextBox.TextProperty, B());
                return ml;
            case FieldKind.Date:
                var dp = new DatePicker();
                dp.SetBinding(DatePicker.SelectedDateProperty, B());
                return dp;
            case FieldKind.Check:
                var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center };
                cb.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, B());
                return cb;
            case FieldKind.Combo:
                var combo = new ComboBox { ItemsSource = f.Items };
                if (f.DisplayPath != null) combo.DisplayMemberPath = f.DisplayPath;
                else combo.ItemTemplate = LabelTemplate(); // libellés français des énumérations
                if (f.ValuePath != null)
                {
                    combo.SelectedValuePath = f.ValuePath;
                    combo.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, B());
                }
                else combo.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedItemProperty, B());
                return combo;
            case FieldKind.Password:
                var pb = new PasswordBox();
                _passwords[f.Path] = pb;
                return pb;
            case FieldKind.ReadOnly:
                var ro = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold };
                ro.SetBinding(TextBlock.TextProperty, new Binding(f.Path) { Mode = BindingMode.OneWay });
                return ro;
            default:
                var tb = new TextBox();
                var binding = B();
                if (f.Kind is FieldKind.Int or FieldKind.Decimal) binding.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
                tb.SetBinding(TextBox.TextProperty, binding);
                if (f.Kind is FieldKind.Int or FieldKind.Decimal) tb.HorizontalContentAlignment = HorizontalAlignment.Right;
                return tb;
        }
    }

    private static DataTemplate LabelTemplate()
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding { Converter = new EnumLabelConverter() });
        return new DataTemplate { VisualTree = text };
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        // Force la mise à jour des TextBox numériques (UpdateSourceTrigger = LostFocus).
        foreach (var tb in _inputs.OfType<TextBox>())
            tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

        if (_inputs.Any(Validation.GetHasError))
        {
            _error.Text = "Certaines valeurs sont invalides (nombre ou date mal saisi).";
            return;
        }
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(_validateObject, new ValidationContext(_validateObject), results, true))
        {
            _error.Text = string.Join("\n", results.Select(r => "• " + Translate(r)));
            return;
        }
        var extra = _extraValidation?.Invoke();
        if (!string.IsNullOrEmpty(extra)) { _error.Text = extra; return; }
        DialogResult = true;
    }

    private static string Translate(ValidationResult r)
    {
        var field = r.MemberNames.FirstOrDefault() ?? "";
        var msg = r.ErrorMessage ?? "";
        if (msg.Contains("is required")) return $"Le champ {field} est obligatoire.";
        if (msg.Contains("not a valid e-mail")) return $"Le champ {field} doit être une adresse e-mail valide.";
        if (msg.Contains("must be between")) return $"La valeur de {field} est hors limites.";
        if (msg.Contains("maximum length")) return $"Le champ {field} est trop long.";
        return msg;
    }
}
