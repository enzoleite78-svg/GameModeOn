// ======================================================================================================
//  ARQUIVO: Views/RecadoWindow.cs
//  RECADO NA TV (3.4.49): mensagem do celular em letras grandes na tela principal, por alguns segundos, sem tirar o foco do jogo. Rota /recado do ControlServer. Jogos em tela cheia exclusiva podem esconder.
// ======================================================================================================
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using GameModeOn.Core;

namespace GameModeOn.Views
{
    public sealed class RecadoWindow : JanelaPorCima
    {
        public const int Maximo = 140;
        static RecadoWindow _atual;

        /// <summary>Uma linha só, sem caracteres de controle, até 140 letras.</summary>
        public static string Limpar(string t)
        {
            t = string.Join(" ", new string((t ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (t.Length <= Maximo) return t;
            int n = char.IsHighSurrogate(t[Maximo - 1]) ? Maximo - 1 : Maximo;   // não corta um emoji ao meio
            return t.Substring(0, n);
        }

        public static void Mostrar(string texto, string de) => Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                _atual?.Sumir(0);
                var w = _atual = new RecadoWindow(texto, de);
                w.Closed += (s, e) => { if (ReferenceEquals(_atual, w)) _atual = null; };
                w.Aparecer(220);
                if (ConfigService.Atual.SomAbertura) SomAbertura.Recado();
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Clamp(5000 + texto.Length * 60, 6000, 13000)) };
                t.Tick += (s, e) => { t.Stop(); w.Sumir(350); };
                t.Start();
            }
            catch (Exception ex) { Log.Warn("Recado: " + ex.Message); }
        }));

        RecadoWindow(string texto, string de) : base(true, false)
        {
            Title = "Recado"; AllowsTransparency = true; Background = Brushes.Transparent;
            var p = new StackPanel();
            p.Children.Add(new TextBlock { Text = "💬  " + (de.Length > 0 ? "Recado de " + de : "Recado"), FontSize = 30, Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
            p.Children.Add(new TextBlock { Text = texto, FontSize = texto.Length > 70 ? 54 : 76, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 14, 0, 6) });
            var caixa = new Border { Child = p, Background = Tinta(232, Color.FromRgb(14, 17, 24)), BorderBrush = Tinta(90, Colors.White), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(36), Padding = new Thickness(64, 34, 64, 40), MaxWidth = 1560, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 90, 0, 0) };
            var palco = new Grid { Width = 1920, Height = 1080 }; palco.Children.Add(caixa);
            Content = new Viewbox { Child = palco, Stretch = Stretch.Uniform };
        }
    }
}
