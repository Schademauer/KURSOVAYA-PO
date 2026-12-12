using System.Collections.Generic;
using System.Linq;
using System.Windows;
using CoffeeKurs.BLL.Models;
using OxyPlot;
using OxyPlot.Series;

namespace CoffeeKurs.PL
{
    public partial class ReportChartWindow : Window
    {
        public ReportChartWindow(IEnumerable<ProductSalesDto> products)
        {
            InitializeComponent();
            BuildPieChart(products);
        }

        private void BuildPieChart(IEnumerable<ProductSalesDto> products)
        {
            var model = new PlotModel
            {
                Background = OxyColors.White,
                PlotAreaBorderThickness = new OxyThickness(0)
            };

            var pieSeries = new PieSeries
            {
                StrokeThickness = 2.0,
                Stroke = OxyColors.White,
                InsideLabelPosition = 0.6,
                AngleSpan = 360,
                StartAngle = 0,
                FontSize = 13,
                InsideLabelFormat = "{2:0.#}%",
                OutsideLabelFormat = "{1}: {0:0} ₽"
            };

            OxyColor[] palette =
            {
                OxyColor.Parse("#C17F59"),
                OxyColor.Parse("#4A3728"),
                OxyColor.Parse("#D97706"),
                OxyColor.Parse("#16A34A"),
                OxyColor.Parse("#2563EB"),
                OxyColor.Parse("#8B7355"),
                OxyColor.Parse("#DC2626"),
                OxyColor.Parse("#7C3AED")
            };

            int i = 0;
            foreach (var item in products.Where(p => p.TotalSum > 0))
            {
                pieSeries.Slices.Add(new PieSlice(item.ProductName, (double)item.TotalSum)
                {
                    Fill = palette[i % palette.Length],
                    IsExploded = i == 0
                });
                i++;
            }

            model.Series.Add(pieSeries);
            SalesPlotView.Model = model;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}