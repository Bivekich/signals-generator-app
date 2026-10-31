using System;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    /// <summary>
    /// Генераторы сигналов. Параметры передаются снаружи; к UI не обращается.
    /// </summary>
    internal static class Tools
    {
        public static SingleChannelSignal Line(float len, float freq, float k, float b)
        {
            int count = (int)(len * freq + 0.5);
            float[] y = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / freq;
                y[i] = k * t + b;
            }
            return new SingleChannelSignal(y, freq);
        }

        public static SingleChannelSignal Sin(float len, float freq, float period, float phase, float scale)
        {
            int count = (int)(len * freq + 0.5);
            float[] y = new float[count];
            float diff = 1 / freq;
            for (int i = 0; i < count; i++)
            {
                float t = i * diff;
                y[i] = scale * (float)Math.Sin((t - phase) * 2 * Math.PI / period);
            }
            return new SingleChannelSignal(y, freq);
        }

        public static SingleChannelSignal Noise(float len, float freq, float R)
        {
            Random random = new Random();
            int count = (int)(len * freq + 0.5);
            float[] y = new float[count];
            for (int i = 0; i < count; i++)
                y[i] = (float)(random.NextDouble() * 2 * R - R);
            return new SingleChannelSignal(y, freq);
        }
    }
}
