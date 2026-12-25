// ======================================================================================================
//  ARQUIVO: Views/JanelaPorCima.cs
//  3.4.49: base das janelas que aparecem por cima de tudo sem bordas (abertura de console, recado, soneca). Cobre um retangulo em PIXELS do Windows (funciona com telas de escalas diferentes) e,
//  se passiva, nunca rouba o foco do jogo nem recebe cliques.
// ======================================================================================================
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GameModeOn.Core;

namespace GameModeOn.Views
{
    public abstract class JanelaPorCima : Window
    {
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int w, int a, uint flags);
        readonly bool _passiva, _todas;
        bool _saindo;

        /// <param name="passiva">true = não pega o foco e o clique atravessa.</param>
        /// <param name="todasAsTelas">true = cobre todos os monitores; false = só o principal.</param>
        protected JanelaPorCima(bool passiva, bool todasAsTelas)
        {
            _passiva = passiva; _todas = todasAsTelas;
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
            ShowActivated = !passiva; Focusable = !passiva; WindowStartupLocation = WindowStartupLocation.Manual; Opacity = 0;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"); Foreground = Brushes.White;
            SourceInitialized += (s, e) =>
            {
                if (_passiva)
                {
                    var h = new WindowInteropHelper(this).Handle;
                    Native.SetWindowLong(h, Native.GWL_EXSTYLE, Native.GetWindowLong(h, Native.GWL_EXSTYLE) | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TRANSPARENT);
                }
                Posicionar();
            };
        }

        /// <summary>Volta a ocupar a tela (as telas podem ter mudado).</summary>
        public void Posicionar()
        {
            var h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero) return;
            var r = _todas ? System.Windows.Forms.SystemInformation.VirtualScreen : System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? System.Windows.Forms.SystemInformation.VirtualScreen;
            // duas vezes: numa tela com outra escala, a primeira muda o DPI e a segunda acerta o tamanho
            for (int i = 0; i < 2; i++) SetWindowPos(h, new IntPtr(-1), r.X, r.Y, r.Width, r.Height, _passiva ? 0x0010u : 0u);
        }

        protected void Aparecer(int ms = 180) { Show(); BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms))); }

        public void Sumir(int ms)
        {
            if (_saindo) return;
            _saindo = true; IsHitTestVisible = false;
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms));
            a.Completed += (s, e) => { try { Close(); } catch { } };
            BeginAnimation(OpacityProperty, a);
        }

        protected static SolidColorBrush Tinta(byte a, Color c) { var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze(); return b; }
    }
}
