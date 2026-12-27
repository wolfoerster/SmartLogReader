//******************************************************************************************
// Copyright © 2017 - 2025 Wolfgang Foerster (wolfoerster@gmx.de)
//
// This file is part of the SmartLogReader project which can be found on github.com
//
// SmartLogReader is free software: you can redistribute it and/or modify it under the terms 
// of the GNU General Public License as published by the Free Software Foundation, 
// either version 3 of the License, or (at your option) any later version.
// 
// SmartLogReader is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; 
// without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. 
// See the GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <http://www.gnu.org/licenses/>.
//******************************************************************************************

using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls;
using System.Collections.Generic;

namespace SmartLogReader
{
    public class ColorBox : ComboBox
    {
        static ColorBox()
        {
            AddColor(040, 040, 100);
            AddColor(060, 060, 060);
            AddColor(000, 000, 000);
            AddColor(140, 080, 020);
            AddColor(160, 000, 000);
            AddColor(140, 000, 140);
            AddColor(020, 120, 020);
            AddColor(000, 100, 100);
            AddColor(000, 080, 000);
            AddColor(080, 080, 140);
        }

        static void AddColor(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            MyBrushes.Add(brush);
        }

        private static readonly List<SolidColorBrush> MyBrushes = new List<SolidColorBrush>();

        public static SolidColorBrush GetBrush(int index)
            => (index >= 0 && index < MyBrushes.Count) ? MyBrushes[index] : Brushes.Transparent;

        public ColorBox()
        {
            foreach (var brush in MyBrushes)
            {
                var rectangle = new Rectangle
                {
                    Width = 20,
                    Height = 15,
                    Fill = brush,
                    Stroke = Brushes.White,
                    StrokeThickness = 1,
                };

                var border = new Border
                {
                    Width = 30,
                    Height = 20,
                    Background = Brushes.Black,
                };

                border.Child = rectangle;
                Items.Add(border);
            }
        }
    }
}
