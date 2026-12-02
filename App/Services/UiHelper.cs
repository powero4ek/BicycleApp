using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VeloDrive.Services
{
    public static class UiHelper
    {
        /// <summary>Находится ли элемент внутри кнопки (чтобы клик по кнопке в карточке не открывал саму карточку).</summary>
        public static bool IsInsideButton(DependencyObject element)
        {
            while (element != null)
            {
                if (element is Button)
                {
                    return true;
                }

                if (element is Visual)
                {
                    element = VisualTreeHelper.GetParent(element);
                }
                else
                {
                    element = LogicalTreeHelper.GetParent(element);
                }
            }

            return false;
        }
    }
}
