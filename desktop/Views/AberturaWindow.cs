// ======================================================================================================
//  ARQUIVO: Views/AberturaWindow.cs
//  ABERTURA DE CONSOLE (3.4.49): animacao que cobre as telas enquanto um modo troca monitor, som e launcher. Abertura (estatica) controla; AberturaWindow e a arte no monitor principal; FundoPreto cobre os outros.
//  Quem chama: App liga ModeService.Cobrir -> Mostrar e ModeService.Descobrir -> Terminar. So comeca depois que os programas fecharam (eles podem perguntar "deseja salvar?").
//  Nunca prende a pessoa: se o modo deu errado some na hora, tem limite de 15 s e o clique atravessa. O som e gerado aqui mesmo (nada gravado de outro lugar) e so toca no fim, quando a saida de audio ja e a do modo.
// ======================================================================================================
using System;
using System.IO;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using GameModeOn.Core;
using GameModeOn.Services;

namespace GameModeOn.Views
{
    public static class Abertura
    {
        const int MinimoMs = 2200, EsperaLauncherMs = 5000, LimiteMs = 15000;
        static AberturaWindow _arte; static FundoPreto _fundo; static DispatcherTimer _relogio;
        static DateTime _inicio, _fim; static bool _previa;

        static void NaTela(Action a) => Application.Current?.Dispatcher.BeginInvoke(new Action(() => { try { a(); } catch (Exception ex) { Log.Warn("Abertura: " + ex.Message); Fechar(0); } }));

        public static void Mostrar(string modo, string cor) => NaTela(() => Abrir(modo, cor, false));

        /// <summary>Botão "Ver a abertura": não troca nada no PC.</summary>
        public static void Previa()
        {
            var m = ModeService.ModoPadrao();
            NaTela(() => { Abrir(m?.Nome ?? "Modo Jogo", m?.Cor ?? "#3DDC84", true); Pronto(); });
        }

        public static void Terminar(bool deuCerto) => NaTela(() => { if (_arte == null) return; if (deuCerto) Pronto(); else Fechar(120); });

        static void Abrir(string modo, string cor, bool previa)
        {
            Fechar(0);
            _previa = previa; _inicio = DateTime.UtcNow; _fim = DateTime.MaxValue;
            if (System.Windows.Forms.Screen.AllScreens.Length > 1 || !previa) { _fundo = new FundoPreto(); _fundo.Abrir(); }
            _arte = new AberturaWindow(modo, ThemeService.CorDe(cor, Color.FromRgb(0x3D, 0xDC, 0x84))); _arte.Abrir();
            _relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _relogio.Tick += (s, e) => Olhar();
            _relogio.Start();
        }

        static void Pronto()
        {
            _fim = DateTime.UtcNow;
            _arte.Acender();
            if (ConfigService.Atual.SomAbertura) SomAbertura.Tocar();
        }

        static void Olhar()
        {
            var agora = DateTime.UtcNow; double total = (agora - _inicio).TotalMilliseconds;
            if (total > LimiteMs) { Fechar(300); return; }
            _fundo?.Posicionar(); _arte?.Posicionar();   // o modo pode ter trocado a tela principal
            if (_fim == DateTime.MaxValue || total < MinimoMs || (agora - _fim).TotalMilliseconds < 1700) return;
            // espera o launcher aparecer, para a área de trabalho não piscar no meio
            if (_previa || ModoMouseService.NaFrente().telaCheia || (agora - _fim).TotalMilliseconds > EsperaLauncherMs) Fechar(450);
        }

        static void Fechar(int ms)
        {
            _relogio?.Stop(); _relogio = null;
            var a = _arte; var f = _fundo; _arte = null; _fundo = null;
            f?.Sumir(ms); a?.Sumir(ms);
        }
    }

    sealed class FundoPreto : JanelaPorCima
    {
        public FundoPreto() : base(true, true) { AllowsTransparency = true; Background = Brushes.Black; }
        public void Abrir() => Aparecer(160);
    }

    sealed class AberturaWindow : JanelaPorCima
    {
        readonly Ellipse _brilho, _anel; readonly TextBlock _nome, _sub; readonly ScaleTransform _escala = new(0.6, 0.6), _escalaAnel = new(0.75, 0.75);

        public AberturaWindow(string modo, Color cor) : base(true, false)
        {
            AllowsTransparency = true; Title = "Abertura";
            Background = new RadialGradientBrush(Color.FromRgb((byte)(cor.R * 0.13 + 6), (byte)(cor.G * 0.13 + 7), (byte)(cor.B * 0.13 + 10)), Color.FromRgb(4, 5, 8)) { RadiusX = 0.75, RadiusY = 0.9 };
            var palco = new Grid { Width = 1920, Height = 1080 };
            _brilho = new Ellipse { Width = 760, Height = 760, Opacity = 0, RenderTransform = _escala, RenderTransformOrigin = new Point(0.5, 0.5), Fill = new RadialGradientBrush(Color.FromArgb(150, cor.R, cor.G, cor.B), Color.FromArgb(0, cor.R, cor.G, cor.B)) };
            _anel = new Ellipse { Width = 300, Height = 300, Stroke = new SolidColorBrush(cor), StrokeThickness = 7, Opacity = 0, RenderTransform = _escalaAnel, RenderTransformOrigin = new Point(0.5, 0.5) };
            var marca = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0,0 L 0,92 L 78,46 Z"), Fill = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
            var centro = new Grid { Margin = new Thickness(0, 0, 0, 170) };
            centro.Children.Add(_brilho); centro.Children.Add(_anel); centro.Children.Add(marca);
            _nome = new TextBlock { Text = modo, FontSize = 74, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 1500, HorizontalAlignment = HorizontalAlignment.Center };
            _sub = new TextBlock { Text = "Preparando…", FontSize = 28, Opacity = 0.65, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 170) };
            textos.Children.Add(_nome); textos.Children.Add(_sub);
            palco.Children.Add(centro); palco.Children.Add(textos);
            Content = new Viewbox { Child = palco, Stretch = Stretch.Uniform };
        }

        static DoubleAnimation A(double de, double para, int ms, bool vaiVolta = false) => new(de, para, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = vaiVolta ? EasingMode.EaseInOut : EasingMode.EaseOut }, AutoReverse = vaiVolta, RepeatBehavior = vaiVolta ? RepeatBehavior.Forever : new RepeatBehavior(1) };

        public void Abrir()
        {
            Aparecer(200);
            _anel.BeginAnimation(OpacityProperty, A(0, 1, 700));
            _escalaAnel.BeginAnimation(ScaleTransform.ScaleXProperty, A(0.75, 1, 900)); _escalaAnel.BeginAnimation(ScaleTransform.ScaleYProperty, A(0.75, 1, 900));
            _brilho.BeginAnimation(OpacityProperty, A(0.25, 0.7, 900, true));
        }

        /// <summary>Tudo pronto: o brilho cresce.</summary>
        public void Acender()
        {
            _sub.Text = "Bom jogo!";
            _brilho.BeginAnimation(OpacityProperty, A(0.5, 1, 500));
            _escala.BeginAnimation(ScaleTransform.ScaleXProperty, A(0.6, 1.9, 1500)); _escala.BeginAnimation(ScaleTransform.ScaleYProperty, A(0.6, 1.9, 1500));
        }
    }

    /// <summary>Três notas que sobem, feitas por conta (senoides). Sai pela saída padrão do Windows.</summary>
    static class SomAbertura
    {
        const int Taxa = 44100;
        static byte[] _abertura, _recado;

        public static void Tocar() => Soar(_abertura ??= Gerar(1.9, (0.00, 261.63), (0.16, 392.00), (0.32, 523.25), (0.48, 783.99)));
        public static void Recado() => Soar(_recado ??= Gerar(0.9, (0.00, 659.25), (0.14, 880.00)));

        static void Soar(byte[] wav) => Task.Run(() => { try { using var p = new SoundPlayer(new MemoryStream(wav)); p.PlaySync(); } catch (Exception ex) { Log.Warn("Som: " + ex.Message); } });

        static byte[] Gerar(double segundos, params (double em, double hz)[] notas)
        {
            int n = (int)(segundos * Taxa);
            using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
            w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Taxa); w.Write(Taxa * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Taxa, v = 0;
                foreach (var (em, hz) in notas)
                {
                    double d = t - em; if (d < 0) continue;
                    double envelope = Math.Min(1, d / 0.015) * Math.Exp(-d * 3.2);
                    v += envelope * (Math.Sin(2 * Math.PI * hz * d) + 0.28 * Math.Sin(4 * Math.PI * hz * d));
                }
                v *= 0.13 * Math.Min(1, (segundos - t) / 0.15);   // baixo de propósito, e sem estalo no fim
                w.Write((short)(Math.Clamp(v, -1, 1) * short.MaxValue));
            }
            w.Flush(); return ms.ToArray();
        }
    }
}
