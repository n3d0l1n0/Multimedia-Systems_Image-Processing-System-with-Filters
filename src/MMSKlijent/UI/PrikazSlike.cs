using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MmsKlijent
{

    public sealed class PrikazSlike : Panel
    {
        private Image? _slika;
        private float _zum = 1.0f;
        private PointF _pomeraj = PointF.Empty;
        private Point _zadnjaPozicijaMisa;
        private bool _pomera;
        private bool _trebaUklopiti;

        public PrikazSlike()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            MouseDown += NaPritisak;
            MouseMove += NaPomeraj;
            MouseUp += (s, e) => _pomera = false;
            MouseEnter += (s, e) => { if (CanFocus) Focus(); };
        }

        public void PostaviSliku(Image? slika)
        {
            _slika?.Dispose();
            _slika = slika;
            _trebaUklopiti = true;
            UklopiUPanel();
            Invalidate();
        }

        public void Resetuj()
        {
            _trebaUklopiti = true;
            UklopiUPanel();
            Invalidate();
        }

        private void UklopiUPanel()
        {
            if (_slika == null) return;
            if (Width <= 0 || Height <= 0) return;

            float odnosX = (float)Width / _slika.Width;
            float odnosY = (float)Height / _slika.Height;
            _zum = Math.Min(odnosX, odnosY);
            if (_zum <= 0) _zum = 1f;
            _zum = Math.Max(0.05f, Math.Min(10f, _zum));

            float w = _slika.Width * _zum;
            float h = _slika.Height * _zum;
            _pomeraj = new PointF((Width - w) / 2f, (Height - h) / 2f);
            _trebaUklopiti = false;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (_trebaUklopiti) UklopiUPanel();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_slika == null) return;
            _trebaUklopiti = false;
            float stari = _zum;
            _zum *= e.Delta > 0 ? 1.1f : 1f / 1.1f;
            _zum = Math.Max(0.05f, Math.Min(10f, _zum));
            _pomeraj.X = e.X - (e.X - _pomeraj.X) * (_zum / stari);
            _pomeraj.Y = e.Y - (e.Y - _pomeraj.Y) * (_zum / stari);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (CanFocus) Focus();
        }

        private void NaPritisak(object? s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pomera = true;
                _trebaUklopiti = false;
                _zadnjaPozicijaMisa = e.Location;
            }
        }

        private void NaPomeraj(object? s, MouseEventArgs e)
        {
            if (!_pomera) return;
            _pomeraj.X += e.X - _zadnjaPozicijaMisa.X;
            _pomeraj.Y += e.Y - _zadnjaPozicijaMisa.Y;
            _zadnjaPozicijaMisa = e.Location;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_slika == null) return;

            if (_trebaUklopiti) UklopiUPanel();

            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            float w = _slika.Width * _zum;
            float h = _slika.Height * _zum;
            e.Graphics.DrawImage(_slika, _pomeraj.X, _pomeraj.Y, w, h);
        }
    }
}