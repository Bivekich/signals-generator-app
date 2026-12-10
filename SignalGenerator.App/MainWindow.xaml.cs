using Microsoft.Win32;              // OpenFileDialog / SaveFileDialog — окошки выбора файла
using System;                       // базовые типы: Math, EventArgs
using ScottPlot;                    // библиотека для рисования графиков
using System.Collections.Generic;   // List<> — список, который умеет расти
using System.Globalization;         // CultureInfo — как читать числа с точкой (0.5)
using System.IO;                    // StreamReader / StreamWriter — читать и писать файлы
using System.Windows;               // Window, MessageBox — окна WPF
using System.Windows.Controls;      // TextBox, Button и другие контролы
using SignalProcessing.Core;

namespace SignalGenerator.App // namespace = «общая папка имён», чтобы классы проекта были вместе
{
    // partial class = класс разрезан на 2 файла: этот (.cs) + MainWindow.xaml
    // : Window = наше окно является окном WPF
    public partial class MainWindow : Window
    {
        private List<SingleChannelSignal> signalList = new List<SingleChannelSignal>();
        private List<(int start, int end)> outOfRangeMarkers = new List<(int, int)>();

        private readonly ThresholdAnalyzer _analyzer = new ThresholdAnalyzer();
        private SignalMarkerRenderer _markerRenderer;
        private SignalAnalysisResult _analysisResult;

        public MainWindow()
        {
            InitializeComponent();
            SignalTypeComboBox.ItemsSource = Enum.GetValues(typeof(SignalType));
            SignalTypeComboBox.SelectedIndex = 0;

            _markerRenderer = new SignalMarkerRenderer(WpfPlot1.Plot);
            _analyzer.MarkerDetected += ShowMarker;
            _analyzer.MarkerDetected += AppendMarkerRow;
        }

        private void ShowMarker(object sender, MarkerDetectedEventArgs e)
        {
            _markerRenderer.AddMarker(e.Time, e.Value, e.Marker.Direction);
        }

        private void AppendMarkerRow(object sender, MarkerDetectedEventArgs e)
        {
            string direction = e.Marker.Direction == CrossingDirection.Up ? "вверх" : "вниз";
            string time = e.Time.ToString("0.000", CultureInfo.GetCultureInfo("ru-RU"));
            MarkerListBox.Items.Add($"{time} с; {e.Value}; {direction}");
        }

        private void ClearAnalysis()
        {
            if (_markerRenderer != null)
                _markerRenderer.ClearMarkers();
            MarkerListBox.Items.Clear();
            SummaryTextBlock.Text = "Найдено пересечений: 0";
            _analysisResult = null;
        }

        private void addSignal(SingleChannelSignal signal)
        {
            ClearAnalysis();
            signalList.Add(signal);
            WpfPlot1.Plot.Add.ScatterLine(signal.TimeTick, signal.Data);
            WpfPlot1.Plot.Axes.AutoScale();
            WpfPlot1.Refresh();
        }

        private void Button_FindCrossings(object sender, RoutedEventArgs e)
        {
            if (signalList.Count == 0)
            {
                MessageBox.Show("Нет сигнала для анализа.", "Пересечения");
                return;
            }

            if (!float.TryParse(ThresholdTextBox.Text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float threshold) ||
                float.IsNaN(threshold) || float.IsInfinity(threshold))
            {
                MessageBox.Show("Некорректное значение порога.", "Пересечения");
                return;
            }

            ClearAnalysis();
            var signal = signalList[signalList.Count - 1];
            try
            {
                _analysisResult = _analyzer.Analyze(signal, threshold);
                SummaryTextBlock.Text =
                    $"Найдено пересечений: {_analysisResult.Markers.Count}";
            }
            catch (ArgumentException ex)
            {
                ClearAnalysis();
                MessageBox.Show(ex.Message, "Пересечения");
            }
            WpfPlot1.Refresh();
        }

        private void Button_ClearMarkers(object sender, RoutedEventArgs e)
        {
            ClearAnalysis();
            WpfPlot1.Refresh();
        }

        private void SignalTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SignalTypeComboBox.SelectedItem == null)
                return;

            SignalType type = (SignalType)SignalTypeComboBox.SelectedItem;
            SinePanel.Visibility = type == SignalType.Sine ? Visibility.Visible : Visibility.Collapsed;
            LinePanel.Visibility = type == SignalType.Line ? Visibility.Visible : Visibility.Collapsed;
            NoisePanel.Visibility = type == SignalType.Noise ? Visibility.Visible : Visibility.Collapsed;
        }

        private GeneratorParameters ReadParameters(SignalType type)
        {
            switch (type)
            {
                case SignalType.Sine:
                    if (!TryParseField(period_textBox, "Период", out float period) ||
                        !TryParseField(phase_textBox, "Фаза", out float phase) ||
                        !TryParseField(scale_textBox, "Амплитуда", out float amplitude))
                        return null;
                    return new SineParameters { Period = period, Phase = phase, Amplitude = amplitude };

                case SignalType.Line:
                    if (!TryParseField(k_textBox, "k", out float k) ||
                        !TryParseField(b_textBox, "b", out float b))
                        return null;
                    return new LineParameters { K = k, B = b };

                case SignalType.Noise:
                    if (!TryParseField(amplitude_textBox, "Размах", out float range))
                        return null;
                    return new NoiseParameters { Range = range };

                default:
                    MessageBox.Show("Неизвестный тип сигнала.", "Генерация");
                    return null;
            }
        }

        private static bool TryParseField(TextBox box, string name, out float value)
        {
            if (float.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;

            MessageBox.Show($"Некорректное значение поля «{name}».", "Генерация");
            value = 0;
            return false;
        }

        private void Button_Generate(object sender, RoutedEventArgs e)
        {
            if (SignalTypeComboBox.SelectedItem == null)
                return;

            if (!TryParseField(freq_textBox, "Частота", out float samplingRate) ||
                !TryParseField(len_textBox, "Длина", out float duration))
                return;

            SignalType selectedType = (SignalType)SignalTypeComboBox.SelectedItem;
            GeneratorParameters parameters = ReadParameters(selectedType);
            if (parameters == null)
                return;

            try
            {
                var generator = SignalGeneratorFactory.Create(parameters);
                var signal = generator.Generate(new SamplingParameters(samplingRate, duration));
                addSignal(signal);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Генерация");
            }
        }

        private void Button_Delete(object sender, RoutedEventArgs e)
        {
            if (signalList.Count == 0) return;

            ClearAnalysis();
            signalList.RemoveAt(signalList.Count - 1);

            var list = WpfPlot1.Plot.PlottableList;
            if (list.Count > 0)
                WpfPlot1.Plot.Remove(list[list.Count - 1]);

            WpfPlot1.Plot.Axes.AutoScale();
            WpfPlot1.Refresh();
        }

        // Метод кнопки "Сумма"
        private void Button_Sum(object sender, RoutedEventArgs e)
        {
            try
            {
                addSignal(SignalOperations.Sum(signalList));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Сумма");
            }
        }

        // Метод кнопки "Склейка"
        private void Button_Skley(object sender, RoutedEventArgs e)
        {
            try
            {
                addSignal(SignalOperations.Concat(signalList));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Склейка");
            }
        }

        private void Button_Clear(object sender, RoutedEventArgs e)
        {
            ClearAnalysis();
            signalList.Clear();
            outOfRangeMarkers.Clear();
            WpfPlot1.Plot.Clear();
            WpfPlot1.Refresh();
        }

        // Метод кнопки "Загрузить" (загрузить СИГНАЛ из файла)
        private void Button_Load(object sender, RoutedEventArgs e)
        {
            // new = создать объект. OpenFileDialog = стандартное окно «Выберите файл»
            OpenFileDialog myDialog = new OpenFileDialog();
            // Filter = показывать только csv-файлы
            myDialog.Filter = "csv-файл(*.csv)|*.csv";
            // CheckFileExists = нельзя выбрать несуществующий файл
            myDialog.CheckFileExists = true;
            // Multiselect = false = выбрать можно только один файл
            myDialog.Multiselect = false;
            // ShowDialog показывает окно. == true значит пользователь нажал «Открыть»
            if (myDialog.ShowDialog() == true)
                // FileName = путь к выбранному файлу. SignalReader читает csv → сигнал
                addSignal(SingleChannelSignalReader.Read(myDialog.FileName));
        }

        // Метод кнопки "Сохранить" (сохранить СИГНАЛ в файл)
        private void Button_Save(object sender, RoutedEventArgs e)
        {
            // Если сигналов нет — выходим
            if (signalList.Count == 0) return;

            // SaveFileDialog = окно «Куда сохранить файл»
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "csv-файл (*.csv)|*.csv"; // только csv
            saveFileDialog.FileName = "MySignal";             // имя по умолчанию
            saveFileDialog.DefaultExt = "csv";                // расширение .csv

            // Если нажали «Сохранить»
            if (saveFileDialog.ShowDialog() == true)
                // Берём ПОСЛЕДНИЙ сигнал (Count-1) и пишем его в файл
                SingleChannelSignalWriter.Write(signalList[signalList.Count - 1], saveFileDialog.FileName);
        }

        // Метод кнопки "Фильтр офлайн"
        private void Button_FilterOffline(object sender, RoutedEventArgs e)
        {
            // Нет сигналов — выходим
            if (signalList.Count == 0) return;

            // Freq = частота последнего сигнала в списке
            float freq = signalList[signalList.Count - 1].Frequency;

            // Читаем размер окна из текстового поля (в СЕКУНДАХ) → число float
            // float.Parse = текст → число. CultureInfo.InvariantCulture = точка как 0.5
            float windowSec = float.Parse(window_textBox.Text, CultureInfo.InvariantCulture);

            // Переводим секунды в количество точек: секунды * частота
            // (int) = отбросить дробную часть. +0.5 = чтобы округлить «по-честному»
            int windowSize = (int)(windowSec * freq + 0.5);

            // % = остаток от деления. Если чётное (остаток 0) — делаем нечётным (+1)
            // Нечётное окно нужно для симметричного офлайн-фильтра
            if (windowSize % 2 == 0) windowSize++;

            // Value = массив чисел сигнала. OfflineFilter.Filter = сгладить весь массив
            float[] filtered = OfflineFilter.Filter(signalList[signalList.Count - 1].Data, windowSize);

            // new SingleChannelSignal = новый сигнал из частоты + отфильтрованных чисел
            addSignal(new SingleChannelSignal(filtered, freq));
        }

        // Метод кнопки "Фильтр онлайн"
        private void Button_FilterOnline(object sender, RoutedEventArgs e)
        {
            // Нет сигналов — выходим
            if (signalList.Count == 0) return;

            // Частота последнего сигнала
            float freq = signalList[signalList.Count - 1].Frequency;

            // Текст окна (секунды) → число float
            float windowSec = float.Parse(window_textBox.Text, CultureInfo.InvariantCulture);

            // Секунды → количество точек. +0.5 для округления
            int windowSize = (int)(windowSec * freq + 0.5);

            // Если чётное — сделать нечётным
            if (windowSize % 2 == 0) windowSize++;

            // data = массив значений последнего сигнала
            float[] data = signalList[signalList.Count - 1].Data;

            // new OnlineFilter = создать онлайн-фильтр с буфером на windowSize точек
            OnlineFilter onlineFilter = new OnlineFilter(windowSize);

            // chunkSize = размер куска. Будем давать данные по 7 точек (как в задании)
            int chunkSize = 7;

            // result = список, куда складываем отфильтрованные числа
            List<float> result = new List<float>();

            // for = цикл. i начинается с 0, пока i < длины, каждый раз i увеличивается на 7
            for (int i = 0; i < data.Length; i += chunkSize)
            {
                // Math.Min = меньшее из двух чисел. В конце сигнала кусок может быть короче 7
                int actualSize = Math.Min(chunkSize, data.Length - i);

                // chunk = маленький массив на actualSize чисел
                float[] chunk = new float[actualSize];

                // Копируем кусок из большого массива data в маленький chunk
                for (int j = 0; j < actualSize; j++)
                    chunk[j] = data[i + j];

                // Filter(chunk) = сгладить кусок. AddRange = дописать все числа в result
                result.AddRange(onlineFilter.Filter(chunk));
            }

            // ToArray = список → обычный массив. Потом новый сигнал и на график
            addSignal(new SingleChannelSignal(result.ToArray(), freq));
        }

        // Метод кнопки "Зашкалы"
        private void Button_Analyze(object sender, RoutedEventArgs e)
        {
            // Нет сигналов — выходим
            if (signalList.Count == 0) return;

            // Частота последнего сигнала (чтобы индекс точки перевести в секунды)
            float freq = signalList[signalList.Count - 1].Frequency;

            // Текст минимума → число float
            float min = float.Parse(min_textBox.Text, CultureInfo.InvariantCulture);

            // Текст максимума → число float
            float max = float.Parse(max_textBox.Text, CultureInfo.InvariantCulture);

            // Минимальная длина зашкала в точках. 1 = даже одна точка считается
            int minDuration = 1;

            // Очистить старые маркеры зашкалов
            outOfRangeMarkers.Clear();

            // Создать анализатор с нашими границами min/max
            var analyzer = new SingleChannelRangeAnalyzer(min, max, minDuration);

            // += подписка на событие. Когда анализатор найдёт зашкал — выполнится код в { }
            // (s, args) => { ... } = короткая функция прямо здесь (лямбда)
            // s = кто послал событие, args = данные (StartIndex, EndIndex)
            analyzer.OutOfRangeDetected += (s, args) =>
            {
                // Добавить пару (начало, конец) в список маркеров
                outOfRangeMarkers.Add((args.StartIndex, args.EndIndex));

                // Индекс точки / частота = время в секундах (для оси X графика)
                float tStart = args.StartIndex / freq;
                float tEnd = args.EndIndex / freq;

                // VerticalLine = вертикальная красная линия на графике
                // #FF0000 = красный цвет в hex
                WpfPlot1.Plot.Add.VerticalLine(tStart, 2, ScottPlot.Color.FromHex("#FF0000"));
                WpfPlot1.Plot.Add.VerticalLine(tEnd, 2, ScottPlot.Color.FromHex("#FF0000"));
            };

            // Запустить анализ массива значений последнего сигнала
            analyzer.Analyze(signalList[signalList.Count - 1].Data);

            WpfPlot1.Plot.Axes.AutoScale(); // подогнать оси
            WpfPlot1.Refresh();             // обновить график

            // MessageBox.Show = всплывающее окошко с текстом
            // $ ste строки = можно вставить {переменную} прямо в текст
            MessageBox.Show($"Найдено выходов за диапазон: {outOfRangeMarkers.Count}", "Анализ");
        }

        // Пустой метод. Visual Studio иногда создаёт такое сама. Ничего не делает.
        private void freq_textBox_TextChanged(object sender, TextChangedEventArgs e) { }

        // Метод кнопки "Сохранить разметку" (разметка = индексы зашкалов, НЕ XAML)
        private void Button_SaveMarkers(object sender, RoutedEventArgs e)
        {
            // Если маркеров нет — показать сообщение и выйти
            if (outOfRangeMarkers.Count == 0)
            {
                MessageBox.Show("Нет разметки для сохранения.", "Сохранение");
                return;
            }

            // Окно «куда сохранить»
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "csv-файл (*.csv)|*.csv";
            saveFileDialog.FileName = "Markers";
            saveFileDialog.DefaultExt = "csv";

            // Если нажали «Сохранить»
            if (saveFileDialog.ShowDialog() == true)
            {
                // using = открыли файл, а в конце блока он сам закроется
                // StreamWriter = писатель текстового файла
                using (StreamWriter writer = new StreamWriter(saveFileDialog.FileName))
                {
                    // foreach = для каждого элемента списка
                    foreach (var marker in outOfRangeMarkers)
                        // WriteLine = записать строку и перейти на новую. Формат: 15;42
                        writer.WriteLine($"{marker.start};{marker.end}");
                }
            }
        }

        // Метод кнопки "Загрузить разметку"
        private void Button_LoadMarkers(object sender, RoutedEventArgs e)
        {
            // Без сигнала некуда рисовать линии — предупреждаем и выходим
            if (signalList.Count == 0)
            {
                MessageBox.Show("Сначала загрузите сигнал.", "Загрузка");
                return;
            }

            // Окно выбора файла
            OpenFileDialog myDialog = new OpenFileDialog();
            myDialog.Filter = "csv-файл(*.csv)|*.csv";
            myDialog.CheckFileExists = true;
            myDialog.Multiselect = false;

            // Если нажали «Открыть»
            if (myDialog.ShowDialog() == true)
            {
                // Очистить старые маркеры
                outOfRangeMarkers.Clear();

                // Частота нужна, чтобы индекс → секунды
                float freq = signalList[signalList.Count - 1].Frequency;

                // StreamReader = читатель текстового файла. using сам закроет файл
                using (StreamReader reader = new StreamReader(myDialog.FileName))
                {
                    // Бесконечный цикл, выходим через break
                    while (true)
                    {
                        // ReadLine = прочитать одну строку. null = файл закончился
                        string line = reader.ReadLine();
                        if (line == null) break;

                        // Split(';') = разрезать строку "15;42" на массив ["15","42"]
                        string[] parts = line.Split(';');

                        // int.Parse = текст → целое число. parts[0] = начало, parts[1] = конец
                        int start = int.Parse(parts[0]);
                        int end = int.Parse(parts[1]);

                        // Сохранить маркер в список
                        outOfRangeMarkers.Add((start, end));

                        // Индекс / частота = время в секундах
                        float tStart = start / freq;
                        float tEnd = end / freq;

                        // Нарисовать две красные вертикальные линии
                        WpfPlot1.Plot.Add.VerticalLine(tStart, 2, ScottPlot.Color.FromHex("#FF0000"));
                        WpfPlot1.Plot.Add.VerticalLine(tEnd, 2, ScottPlot.Color.FromHex("#FF0000"));
                    }
                }

                WpfPlot1.Plot.Axes.AutoScale();
                WpfPlot1.Refresh();
                MessageBox.Show($"Загружено разметок: {outOfRangeMarkers.Count}", "Загрузка");
            }
        }

        private void Button_Resample(object sender, RoutedEventArgs e)
        {
            if (signalList.Count == 0) return;
            try
            {
                float newFreq = float.Parse(newfreq_textBox.Text, CultureInfo.InvariantCulture);
                var last = signalList[signalList.Count - 1];
                var resampled = Resampler.Resample(last, newFreq);

                ClearAnalysis();
                signalList.RemoveAt(signalList.Count - 1);
                var list = WpfPlot1.Plot.PlottableList;
                if (list.Count > 0)
                    WpfPlot1.Plot.Remove(list[list.Count - 1]);

                addSignal(resampled);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Изменить частоту");
            }
        }
    }
}
