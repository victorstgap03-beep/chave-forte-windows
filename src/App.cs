using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace ChaveForte
{
    internal static class App
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool verify = args.Length == 1 && args[0] == "--verificar";
            try
            {
                var application = new Application();
                Window main;
                using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream("ChaveForte.Window"))
                {
                    if (source == null) throw new InvalidOperationException("Janela ausente.");
                    main = (Window)XamlReader.Load(source);
                }
                Rect area = SystemParameters.WorkArea;
                main.MinWidth = Math.Min(main.MinWidth, area.Width);
                main.MinHeight = Math.Min(main.MinHeight, area.Height);
                main.Width = Math.Min(main.Width, area.Width);
                main.Height = Math.Min(main.Height, area.Height);
                var view = new Presenter(main, verify);
                if (verify)
                {
                    view.CheckBindings();
                    return 0;
                }
                return application.Run(main);
            }
            catch (Exception e)
            {
                if (verify)
                {
                    Console.Error.WriteLine("Falha na janela: " + e.GetType().Name + " / " + e.Message);
                    return 1;
                }
                MessageBox.Show("Não foi possível iniciar o Chave Forte. Verifique o .NET Framework e refaça a compilação.",
                    "Chave Forte", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }

    internal sealed class Presenter
    {
        readonly Window w;
        readonly ListBox profiles;
        readonly TextBox search, length, symbols, exclude;
        readonly CheckBox firstLetter, avoid;
        readonly CheckBox[] enabled = new CheckBox[4];
        readonly ComboBox[] minimum = new ComboBox[4];
        readonly ComboBox groupCount, repeat;
        readonly Slider slider;
        readonly Button copy, generate, reveal, erase;
        readonly TextBlock secret, strength, copyStatus;
        readonly Dictionary<string, ListBoxItem> navigation = new Dictionary<string, ListBoxItem>();
        readonly Profile custom = Profile.ById("custom");
        readonly DispatcherTimer debounce = new DispatcherTimer();
        readonly DispatcherTimer tick = new DispatcherTimer();
        readonly Stopwatch copied = new Stopwatch(), exposed = new Stopwatch();
        const int Lifetime = 30;
        const string ClipboardHint = "A cópia expira em 30 s se ainda estiver na área de transferência.";
        readonly bool testing;
        Profile current;
        Generator generator;
        ClipboardGuard clipboard;
        string value;
        bool changing, clearSoon, closed, building, queued;
        int revision;
        double meter;
        bool Custom { get { return current.Id == "custom"; } }

        T Get<T>(string name) where T : class
        {
            T result = w.FindName(name) as T;
            if (result == null) throw new InvalidOperationException("Controle ausente: " + name);
            return result;
        }

        static Brush Paint(string color)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(color);
            b.Freeze();
            return b;
        }

        public Presenter(Window window, bool verify)
        {
            w = window;
            testing = verify;
            profiles = Get<ListBox>("Profiles");
            search = Get<TextBox>("Search");
            length = Get<TextBox>("Length");
            symbols = Get<TextBox>("Symbols");
            exclude = Get<TextBox>("Exclude");
            firstLetter = Get<CheckBox>("FirstLetter");
            avoid = Get<CheckBox>("Avoid");
            groupCount = Get<ComboBox>("GroupCount");
            repeat = Get<ComboBox>("Repeat");
            slider = Get<Slider>("LengthSlider");
            generate = Get<Button>("Generate");
            copy = Get<Button>("Copy");
            reveal = Get<Button>("Reveal");
            erase = Get<Button>("Erase");
            secret = Get<TextBlock>("Secret");
            strength = Get<TextBlock>("Strength");
            copyStatus = Get<TextBlock>("CopyStatus");

            changing = true;
            groupCount.ItemsSource = new string[] { "Livre", "1", "2", "3", "4" };
            repeat.ItemsSource = new string[] { "Permitir", "Não repetir", "No máximo 2" };
            for (int i = 0; i < 4; i++)
            {
                enabled[i] = Get<CheckBox>("Enabled" + i);
                minimum[i] = Get<ComboBox>("Minimum" + i);
                minimum[i].ItemsSource = new int[] { 0, 1, 2, 3 };
                enabled[i].Click += delegate { Edit(); };
                minimum[i].SelectionChanged += delegate { Edit(); };
            }
            groupCount.SelectionChanged += delegate { Edit(); };
            repeat.SelectionChanged += delegate { Edit(); };
            firstLetter.Click += delegate { Edit(); };
            avoid.Click += delegate { Edit(); };
            symbols.TextChanged += delegate { Edit(); };
            exclude.TextChanged += delegate { Edit(); };
            length.TextChanged += delegate { Edit(); };
            slider.ValueChanged += delegate { if (!changing) SetLength((int)Math.Round(slider.Value)); };
            Get<Button>("Minus").Click += delegate { SetLength(current.Length - 1); };
            Get<Button>("Plus").Click += delegate { SetLength(current.Length + 1); };
            Get<Button>("Customize").Click += delegate { Customize(); };
            Get<Button>("ClearSearch").Click += delegate { search.Clear(); search.Focus(); };
            Get<Button>("Help").Click += delegate { Help(); };
            Get<Grid>("Track").SizeChanged += delegate { Meter(); };
            search.TextChanged += delegate { if (!changing) Filter(); };
            profiles.SelectionChanged += delegate
            {
                var item = profiles.SelectedItem as ListBoxItem;
                if (!changing && item != null && item.Tag is string) Select((string)item.Tag);
            };
            generate.Click += delegate { Regenerate(); };
            reveal.Click += delegate { Toggle(); };
            erase.Click += delegate { Discard(); };
            copy.Click += delegate { CopyValue(); };
            debounce.Interval = TimeSpan.FromMilliseconds(160);
            debounce.Tick += delegate { debounce.Stop(); Build(); };
            tick.Interval = TimeSpan.FromMilliseconds(250);
            tick.Tick += delegate { Timers(); };
            w.SourceInitialized += delegate
            {
                clipboard = new ClipboardGuard(new WindowInteropHelper(w).Handle);
                tick.Start();
            };
            w.PreviewKeyDown += Keys;
            w.Deactivated += delegate { Hide(); };
            w.Closing += delegate
            {
                closed = true;
                debounce.Stop(); tick.Stop();
                value = null;
                secret.Inlines.Clear();
                if (clipboard != null && clipboard.Pending)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (clipboard.ClearIfOwned() >= 0) break;
                        Thread.Sleep(18);
                    }
                    if (clipboard.Pending) MessageBox.Show(w,
                        "O Windows está com a área de transferência ocupada. Copie outro texto para substituir a senha.",
                        "Chave Forte", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            changing = false;
            Select("default");
        }

        void Keys(object sender, KeyEventArgs e)
        {
            var mods = Keyboard.Modifiers;
            if (e.Key == Key.Escape)
            {
                Hide();
                if (search.IsKeyboardFocusWithin) search.Clear();
            }
            else if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.C)
            {
                if (copy.IsEnabled) CopyValue();
            }
            else if (mods == ModifierKeys.Control && e.Key == Key.F)
            {
                search.Focus(); search.SelectAll();
            }
            else if (mods == ModifierKeys.Control && e.Key == Key.M) Toggle();
            else if (mods == ModifierKeys.Control && e.Key == Key.L) Discard();
            else if (mods == ModifierKeys.Control && e.Key == Key.G) Regenerate();
            else if (e.Key == Key.Enter && search.IsKeyboardFocusWithin && navigation.Count > 0)
            {
                foreach (ListBoxItem i in profiles.Items)
                {
                    if (!(i.Tag is string)) continue;
                    profiles.SelectedItem = i;
                    i.Focus();
                    break;
                }
            }
            else return;
            e.Handled = true;
        }

        void Filter()
        {
            changing = true;
            string query = search.Text.Trim(), previous = "";
            Get<TextBlock>("SearchHint").Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<Button>("ClearSearch").Visibility = search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            profiles.Items.Clear();
            navigation.Clear();
            foreach (Profile item in Profile.All)
            {
                string words = item.Label + " " + item.Group + " " + item.Id + " " + item.Info;
                if (query.Length > 0 && CultureInfo.GetCultureInfo("pt-BR").CompareInfo.IndexOf(words, query,
                    CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreCase) < 0) continue;
                if (previous != item.Group)
                {
                    previous = item.Group;
                    profiles.Items.Add(new ListBoxItem {
                        Content = previous.ToUpperInvariant(), IsEnabled = false, Focusable = false,
                        IsHitTestVisible = false, FontSize = 11, FontWeight = FontWeights.SemiBold,
                        Foreground = Paint("#476570"), Padding = new Thickness(9, 13, 0, 4)
                    });
                }
                var row = new ListBoxItem { Tag = item.Id, Content = item.Label, Style = (Style)w.FindResource("NavItem") };
                AutomationProperties.SetName(row, item.Label);
                navigation.Add(item.Id, row);
                profiles.Items.Add(row);
                if (item.Id == current.Id) profiles.SelectedItem = row;
            }
            Get<TextBlock>("SearchEmpty").Visibility = navigation.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            changing = false;
        }

        void Select(string id)
        {
            current = id == "custom" ? custom : Profile.ById(id);
            if (navigation.Count == 0 || !navigation.ContainsKey(id))
            {
                changing = true;
                search.Clear();
                Filter();
            }
            changing = true;
            profiles.SelectedItem = navigation[id];
            profiles.ScrollIntoView(navigation[id]);
            Get<TextBlock>("Heading").Text = current.Label;
            Get<TextBlock>("Group").Text = current.Group.ToUpperInvariant();
            Get<TextBlock>("Description").Text = current.Info;
            Get<ScrollViewer>("ContentScroll").ScrollToTop();
            Get<Expander>("Rules").IsExpanded = false;
            Get<Button>("Customize").Content = Custom ? "Restaurar" : "Personalizar";
            Get<StackPanel>("CustomOptions").Visibility = Custom ? Visibility.Visible : Visibility.Collapsed;
            Get<TextBlock>("QuotaHint").Visibility = Custom ? Visibility.Visible : Visibility.Collapsed;
            bool fixedSize = current.Min == current.Max;
            Get<TextBlock>("LengthHint").Text = fixedSize ? "Exatamente " + current.Min + " dígitos"
                : "De " + current.Min + " a " + current.Max + " caracteres";
            slider.Minimum = 1;
            slider.Maximum = current.Max;
            slider.Minimum = current.Min;
            slider.Value = current.Length;
            slider.Visibility = fixedSize ? Visibility.Collapsed : Visibility.Visible;
            length.Text = current.Length.ToString(CultureInfo.InvariantCulture);
            length.IsReadOnly = fixedSize;
            Get<Button>("Minus").Visibility = Get<Button>("Plus").Visibility =
                fixedSize ? Visibility.Collapsed : Visibility.Visible;
            for (int i = 0; i < 4; i++)
            {
                bool on = current.Quota[i] != '-';
                enabled[i].IsChecked = on;
                minimum[i].SelectedIndex = on ? current.Quota[i] - '0' : 1;
                enabled[i].Visibility = minimum[i].Visibility = Custom ? Visibility.Visible : Visibility.Collapsed;
                Get<TextBlock>("ClassName" + i).Visibility = Get<TextBlock>("ClassHint" + i).Visibility =
                    Custom ? Visibility.Collapsed : Visibility.Visible;
            }
            avoid.IsChecked = current.Avoid;
            firstLetter.IsChecked = current.First;
            symbols.Text = current.Symbols;
            exclude.Text = current.Exclude;
            groupCount.SelectedIndex = current.Types;
            repeat.SelectedIndex = current.Run;
            var links = Get<TextBlock>("Links");
            links.Inlines.Clear();
            if (current.Sources.Length > 0)
            {
                foreach (string source in current.Sources.Split('\n'))
                {
                    int separator = source.LastIndexOf(" • ", StringComparison.Ordinal);
                    if (separator < 0) continue;
                    string url = source.Substring(separator + 3);
                    var link = new Hyperlink(new Run(source.Substring(0, separator) + " ↗"));
                    link.ToolTip = "Abrir no navegador\n" + url;
                    link.Foreground = Paint("#006A60");
                    link.Click += delegate
                    {
                        Hide();
                        try
                        {
                            var target = new Uri(url, UriKind.Absolute);
                            if (target.Scheme != Uri.UriSchemeHttps) return;
                            Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });
                        }
                        catch (Exception)
                        {
                            MessageBox.Show(w, "O navegador não abriu. Consulte a fonte no guia do projeto.", "Chave Forte");
                        }
                    };
                    if (links.Inlines.Count > 0) links.Inlines.Add(new LineBreak());
                    links.Inlines.Add(link);
                }
            }
            else links.Inlines.Add(new Run(Custom ? "Regras definidas nesta sessão." : "Modelo do Chave Forte."));
            changing = false;
            Edit();
            if (testing) { debounce.Stop(); Build(); }
        }

        void Customize()
        {
            Profile settings = Custom ? Profile.ById("custom") : current;
            custom.Length = settings.Length;
            custom.Quota = settings.Mode == "paypal" ? "0010" : settings.EffectiveQuota();
            custom.Symbols = settings.Symbols;
            custom.First = settings.First;
            custom.Exclude = settings.Exclude;
            custom.Avoid = settings.Avoid;
            custom.Run = settings.Run;
            custom.Types = settings.Types;
            custom.Info = Custom ? Profile.ById("custom").Info
                : "Ajustes a partir de " + settings.Label + ". Confira os mínimos. Filtros e condições exclusivos do serviço deixam de valer.";
            changing = true;
            search.Clear();
            Filter();
            Select("custom");
        }

        void SetLength(int n)
        {
            n = Math.Max(current.Min, Math.Min(current.Max, n));
            length.Text = n.ToString(CultureInfo.InvariantCulture);
        }

        void RefreshClasses()
        {
            string quota = current.EffectiveQuota();
            var text = new List<string>();
            for (int i = 0; i < 4; i++)
            {
                bool allowed = quota[i] != '-';
                string desc = !allowed ? "Fora do perfil" :
                    (quota[i] == '0' ? "Opcional" : "Mínimo de " + quota[i]);
                Get<TextBlock>("ClassHint" + i).Text = desc;
                Get<Border>("ClassCard" + i).Background = Paint(allowed ? "#EBF6F3" : "#F1F3F4");
                Get<TextBlock>("ClassName" + i).Foreground = Paint(allowed ? "#0E493F" : "#607078");
                minimum[i].IsEnabled = allowed;
                if (allowed) text.Add(Generator.Classes[i] + " (mín. " + quota[i] + ")");
            }
            symbols.IsEnabled = quota[3] != '-';
            var summary = Get<TextBlock>("SymbolsSummary");
            summary.Visibility = !Custom && symbols.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
            string accepted = "";
            foreach (char c in current.Symbols)
                if (accepted.IndexOf(c) < 0 && current.Exclude.IndexOf(c) < 0 &&
                    !(current.Avoid && Generator.Similar.IndexOf(c) >= 0)) accepted += c;
            summary.Text = "Símbolos do perfil   " + accepted;
            var info = new StringBuilder();
            info.Append("Classes permitidas — ").Append(String.Join(", ", text.ToArray())).Append(".");
            if (current.Mode == "nintendo") info.Append(" Use dois ou mais grupos entre letras, números e pontuação.");
            else if (current.Types > 0) info.Append(" Use pelo menos ").Append(current.Types).Append(current.Types == 1 ? " classe." : " classes.");
            if (current.Mode == "zoom") info.Append(" O filtro evita trincas como abc ou 321. Os bits indicam um limite inferior.");
            if (current.Mode == "paypal") info.Append(" É obrigatório um número ou símbolo.");
            if (current.First) info.Append(" O primeiro caractere será uma letra.");
            if (current.Run == 1) info.Append(" Sem caracteres iguais lado a lado.");
            if (current.Run == 2) info.Append(" No máximo duas ocorrências idênticas seguidas.");
            if (current.Mode == "pin") info.Append(" Bloqueia trincas em sequência e duas metades idênticas.");
            if (current.Mode == "caixa") info.Append(" Filtros extras evitam trincas em sequência e mais de duas ocorrências da mesma letra ou número.");
            if (current.Avoid) info.Append(" Ignora ").Append(Generator.Similar).Append(".");
            Get<TextBlock>("RuleDetails").Text = info.ToString();
            Get<Button>("Minus").IsEnabled = current.Length > current.Min;
            Get<Button>("Plus").IsEnabled = current.Length < current.Max;
        }

        void Edit()
        {
            if (changing || current == null) return;
            revision++;
            queued = false;
            debounce.Stop();
            generator = null;
            Forget();
            if (Custom)
            {
                string quota = "";
                for (int i = 0; i < 4; i++)
                    quota += enabled[i].IsChecked == true ? ((char)('0' + minimum[i].SelectedIndex)).ToString() : "-";
                current.Quota = quota;
                current.Symbols = symbols.Text;
                current.Exclude = exclude.Text;
                current.First = firstLetter.IsChecked == true;
                current.Types = groupCount.SelectedIndex;
                current.Run = repeat.SelectedIndex;
            }
            current.Avoid = avoid.IsChecked == true;
            int n;
            if (!Int32.TryParse(length.Text, NumberStyles.None, CultureInfo.InvariantCulture, out n)
                || n < current.Min || n > current.Max)
            {
                RefreshClasses();
                Get<Button>("Minus").IsEnabled = Get<Button>("Plus").IsEnabled = true;
                Warn("Informe um tamanho entre " + current.Min + " e " + current.Max + ".");
                return;
            }
            current.Length = n;
            changing = true;
            slider.Value = n;
            changing = false;
            RefreshClasses();
            Notice(null);
            secret.Text = "…";
            strength.Text = "Aplicando as regras";
            debounce.Start();
        }

        void Build()
        {
            if (closed) return;
            if (building) { queued = true; return; }
            Profile settings = current.Clone();
            int ticket = revision;
            building = true;
            // Uma contagem por vez. Ao mover o controle, só o ajuste mais recente vale.
            Action calculate = delegate
            {
                Generator result = null;
                string problem = null;
                try { result = new Generator(settings); }
                catch (RuleError e) { problem = e.Message; }
                catch (Exception) { problem = "Falha ao verificar as regras. Altere o perfil e tente novamente."; }
                Action apply = delegate
                {
                    building = false;
                    if (closed) return;
                    if (ticket == revision)
                    {
                        generator = result;
                        if (problem != null) Warn(problem);
                        else Regenerate();
                    }
                    if (queued) { queued = false; Build(); }
                };
                if (testing) apply();
                else if (!w.Dispatcher.HasShutdownStarted) w.Dispatcher.BeginInvoke(apply);
            };
            if (testing) calculate();
            else ThreadPool.QueueUserWorkItem(delegate(object state) { calculate(); });
        }

        void Forget()
        {
            exposed.Reset();
            value = null;
            reveal.Content = "Mostrar";
            reveal.IsEnabled = copy.IsEnabled = false;
            generate.IsEnabled = generator != null;
            secret.Inlines.Clear();
            secret.Text = "—";
            AutomationProperties.SetName(secret, "Senha oculta");
            Get<TextBlock>("SecretCaption").Text = "GERADOR DE SENHAS";
            Get<TextBlock>("CopyText").Text = "Copiar senha";
            strength.Text = "Sem senha";
            strength.ToolTip = null;
            strength.Foreground = Paint("#B7D2D8");
            meter = 0;
            Meter();
            if (clipboard != null && clipboard.Pending) ClearClipboard();
            else copyStatus.Text = ClipboardHint;
        }

        void Meter()
        {
            Get<Border>("StrengthBar").Width = Math.Max(0, Get<Grid>("Track").ActualWidth * meter);
        }

        void Notice(string message)
        {
            Get<Border>("Notice").Visibility = String.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
            Get<TextBlock>("NoticeText").Text = message ?? "";
        }

        void Warn(string message)
        {
            Forget();
            strength.Text = "Revise as regras";
            Notice(message);
        }

        void Regenerate()
        {
            if (generator == null) { Edit(); return; }
            Forget();
            try
            {
                using (RandomNumberGenerator random = RandomNumberGenerator.Create())
                {
                    if (random == null) throw new CryptographicException();
                    value = generator.Generate(random);
                }
            }
            catch (RuleError e) { Warn(e.Message); return; }
            catch (Exception)
            {
                Warn("A geração segura falhou. Tente novamente ou reinicie o app.");
                strength.Text = "Senha indisponível";
                return;
            }
            bool pin = current.Mode == "pin";
            int bits = generator.DisplayBits;
            string level = bits < 50 ? "Limitada" : bits < 80 ? "Moderada" : bits < 112 ? "Forte" : "Muito forte";
            string color = bits < 50 ? "#FFD39C" : bits < 80 ? "#FCE991" : "#78EFCA";
            if (current.Filtered)
            {
                strength.Text = pin ? "Proteção limitada  ·  PIN numérico" : "Proteção limitada  ·  formato curto";
            }
            else strength.Text = level + "  ·  " + (current.Mode == "zoom" ? "≥ " : "") + bits + " bits";
            strength.Foreground = Paint(color);
            strength.ToolTip = current.Filtered ? "O filtro adicional reduz o conjunto de combinações."
                : current.Mode == "zoom" ? "Limite inferior calculado sobre um subconjunto sem trincas em sequência."
                : "Bits calculados sobre as combinações possíveis, arredondados para baixo. A classificação é uma referência do app.";
            meter = Math.Min(1.0, bits / 128.0);
            Get<Border>("StrengthBar").Background = strength.Foreground;
            Meter();
            Get<TextBlock>("SecretCaption").Text = pin ? "PIN  ·  " + value.Length + " DÍGITOS"
                : "SENHA  ·  " + value.Length + " CARACTERES";
            if (pin) Notice("PIN curto. Use somente no campo numérico indicado e nunca como senha de uma conta.");
            else if (value.Length < 15 || bits < 80)
                Notice("Proteção reduzida. Se o site permitir, aumente o tamanho ou inclua mais caracteres. Ative a verificação em duas etapas.");
            else Notice(null);
            reveal.IsEnabled = copy.IsEnabled = true;
            Get<TextBlock>("CopyText").Text = pin ? "Copiar PIN" : "Copiar senha";
            Hide();
        }

        void Hide()
        {
            exposed.Reset();
            reveal.Content = "Mostrar";
            if (value == null) return;
            secret.FontSize = 25;
            secret.Text = new String('•', Math.Min(value.Length, 24));
            AutomationProperties.SetName(secret, "Senha oculta. Use Mostrar para revelar por quinze segundos.");
        }

        void Toggle()
        {
            if (value == null) return;
            if (exposed.IsRunning) { Hide(); return; }
            exposed.Restart();
            reveal.Content = "Ocultar";
            secret.Inlines.Clear();
            secret.FontSize = value.Length <= 24 ? 25 : (value.Length <= 48 ? 21 : 17);
            Brush digit = Paint("#7AEFCC"), sign = Paint("#FED28C"), letters = Paint("#F4FFFF");
            foreach (char c in value)
                secret.Inlines.Add(new Run(c.ToString()) {
                    Foreground = Char.IsDigit(c) ? digit : Char.IsLetter(c) ? letters : sign
                });
            AutomationProperties.SetName(secret, "Senha visível por quinze segundos");
        }

        void CopyValue()
        {
            if (value == null || clipboard == null) return;
            Hide();
            bool ok;
            try { ok = clipboard.Copy(value); }
            catch (Exception) { ok = false; }
            if (!ok)
            {
                copyStatus.Text = "Não foi possível copiar. Feche outros aplicativos de cópia e tente novamente.";
                return;
            }
            clearSoon = false;
            copied.Restart();
            Get<TextBlock>("CopyText").Text = current.Mode == "pin" ? "Copiado" : "Copiada";
            copyStatus.Text = "Cópia feita. Limpeza em 30 s.";
        }

        void ClearClipboard()
        {
            if (clipboard == null) return;
            int code = clipboard.ClearIfOwned();
            clearSoon = code < 0;
            copied.Reset();
            copyStatus.Text = code == 1 ? "Cópia removida da área de transferência."
                : code == 0 ? ClipboardHint : "Área de transferência ocupada. Tentando apagar a cópia…";
        }

        void Discard()
        {
            revision++;
            queued = false;
            debounce.Stop();
            Forget();
            if (generator != null)
            {
                Notice(null);
                strength.Text = "Senha descartada";
            }
            else if (!closed)
            {
                // Não gerar automaticamente depois de um pedido de limpeza.
                generate.IsEnabled = true;
                strength.Text = "Senha descartada";
            }
        }

        void Timers()
        {
            if (exposed.IsRunning && exposed.Elapsed >= TimeSpan.FromSeconds(15)) Hide();
            if (clipboard == null || !clipboard.Pending) return;
            if (clipboard.Replaced())
            {
                copied.Reset();
                clearSoon = false;
                copyStatus.Text = "A cópia foi substituída. O novo conteúdo foi preservado.";
                Get<TextBlock>("CopyText").Text = current.Mode == "pin" ? "Copiar PIN" : "Copiar senha";
                return;
            }
            int remaining = Lifetime - (int)copied.Elapsed.TotalSeconds;
            if (remaining <= 0 || clearSoon) ClearClipboard();
            else copyStatus.Text = "Cópia feita. Limpeza em " + remaining + " s.";
            if (remaining <= 0 || remaining < Lifetime - 1)
                Get<TextBlock>("CopyText").Text = current.Mode == "pin" ? "Copiar PIN" : "Copiar senha";
        }

        void Help()
        {
            Hide();
            MessageBox.Show(w,
                "Escolha o perfil do site. Se não o encontrar, use Personalizada e copie as regras do formulário. " +
                "Mudar uma regra descarta a senha atual. Guarde cada senha em um gerenciador confiável.\n\n" +
                "A geração usa o gerador criptográfico do Windows por meio do .NET. O app não grava senhas e não consulta servidores. " +
                "Os links de fontes abrem o navegador somente quando você clica.\n\n" +
                "O app solicita ao Windows que exclua a cópia do histórico e da sincronização. Ele tenta limpá-la após 30 segundos, " +
                "ao trocar de senha ou ao sair. Outros programas ainda podem ler a cópia. Uma falha ou interrupção do app pode impedir a limpeza.\n\n" +
                "Os bits indicam o tamanho do conjunto de combinações. Não medem a segurança do site nem garantem aprovação. " +
                "Prefira senhas longas e únicas com autenticação em duas etapas.\n\n" +
                "Ctrl+F  Buscar perfil       Ctrl+G  Gerar outra\nCtrl+M  Mostrar ou ocultar       Esc  Ocultar\n" +
                "Ctrl+Shift+C  Copiar       Ctrl+L  Limpar",
                "Chave Forte  •  Ajuda e privacidade", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        internal void CheckBindings()
        {
            foreach (Profile p in Profile.All)
            {
                Select(p.Id);
                if (value == null || value.Length != p.Length || !copy.IsEnabled || !reveal.IsEnabled)
                    throw new InvalidOperationException("Perfil indisponível: " + p.Id);
                Toggle();
                if (secret.Text != value) throw new InvalidOperationException("Exibição inválida.");
                Hide();
                if (secret.Text.IndexOf('•') < 0) throw new InvalidOperationException("Falha ao ocultar.");
            }
            Select("govbr");
            Customize();
            if (!Custom || current.Length != 24) throw new InvalidOperationException("Falha ao personalizar.");
            length.Text = "1";
            if (copy.IsEnabled || value != null) throw new InvalidOperationException("Cópia obsoleta.");
            length.Text = "24";
            debounce.Stop();
            Build();
            Discard();
            if (copy.IsEnabled || value != null) throw new InvalidOperationException("Falha ao descartar.");
            search.Text = "itau";
            if (!navigation.ContainsKey("six")) throw new InvalidOperationException("Falha de busca.");
            debounce.Stop();
            tick.Stop();
        }
    }
}
