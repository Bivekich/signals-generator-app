using System;
using System.Collections.Generic;
using ScottPlot;
using ScottPlot.Plottables;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    /// <summary>
    /// Отображение маркеров пересечения порога на графике ScottPlot.
    /// </summary>
    public sealed class SignalMarkerRenderer
    {
        private readonly Plot _plot;
        private readonly List<IPlottable> _plottables = new List<IPlottable>();

        /// <summary>
        /// Создаёт средство отображения маркеров.
        /// </summary>
        /// <param name="plot">График ScottPlot.</param>
        /// <exception cref="ArgumentNullException">Если <paramref name="plot"/> равен null.</exception>
        public SignalMarkerRenderer(Plot plot)
        {
            if (plot == null)
                throw new ArgumentNullException(nameof(plot));
            _plot = plot;
        }

        /// <summary>
        /// Добавляет метку в точке (time, value); вверх — зелёная, вниз — красная.
        /// </summary>
        public void AddMarker(float time, float value, CrossingDirection direction)
        {
            var color = direction == CrossingDirection.Up
                ? Color.FromHex("#00AA00")
                : Color.FromHex("#FF0000");
            Marker marker = _plot.Add.Marker(
                time, value, MarkerShape.FilledCircle, 9, color);
            _plottables.Add(marker);
        }

        /// <summary>
        /// Удаляет с графика только объекты маркеров, кривые сигналов сохраняются.
        /// </summary>
        public void ClearMarkers()
        {
            foreach (IPlottable plottable in _plottables)
                _plot.Remove(plottable);
            _plottables.Clear();
        }
    }
}
