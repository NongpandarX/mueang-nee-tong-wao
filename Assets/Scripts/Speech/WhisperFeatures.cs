using System;
using System.Threading;

public sealed class WhisperFeatures
{
    private const int N = 400;
    private const int Bins = 201;
    private const int Mels = 80;
    private const int Frames = 3000;

    private readonly double[,] cosine = new double[Bins, N];
    private readonly double[,] sine = new double[Bins, N];
    private readonly double[,] filters = new double[Mels, Bins];

    public WhisperFeatures()
    {
        // Periodic Hann window และตาราง DFT
        for (int k = 0; k < Bins; k++)
        for (int n = 0; n < N; n++)
        {
            double window = 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / N);
            double angle = 2 * Math.PI * k * n / N;

            cosine[k, n] = window * Math.Cos(angle);
            sine[k, n] = window * Math.Sin(angle);
        }

        // Slaney Mel filter bank: 0–8000 Hz
        double[] edges = new double[Mels + 2];
        double maxMel = 15 + Math.Log(8) / (Math.Log(6.4) / 27);

        for (int i = 0; i < edges.Length; i++)
        {
            double mel = maxMel * i / (Mels + 1);

            edges[i] = mel < 15
                ? mel * 200 / 3
                : 1000 * Math.Exp((mel - 15) * Math.Log(6.4) / 27);
        }

        for (int m = 0; m < Mels; m++)
        for (int k = 0; k < Bins; k++)
        {
            double hz = k * 16000.0 / N;

            double left =
                (hz - edges[m]) / (edges[m + 1] - edges[m]);

            double right =
                (edges[m + 2] - hz) / (edges[m + 2] - edges[m + 1]);

            filters[m, k] =
                Math.Max(0, Math.Min(left, right))
                * 2 / (edges[m + 2] - edges[m]);
        }
    }

    public float[] Extract(float[] pcm, CancellationToken cancel)
    {
        if (pcm == null || pcm.Length == 0 || pcm.Length > 480000)
        {
            throw new ArgumentException(
                "Expected mono 16 kHz audio, up to 30 seconds.");
        }

        var features = new float[Mels * Frames];
        var frame = new double[N];
        var power = new double[Bins];

        float maxLog = float.NegativeInfinity;

        for (int t = 0; t < Frames; t++)
        {
            cancel.ThrowIfCancellationRequested();

            bool nonzero = false;

            for (int n = 0; n < N; n++)
            {
                // Centered STFT พร้อม reflect padding
                int index = t * 160 + n - N / 2;

                if (index < 0)
                    index = -index;

                if (index >= 480000)
                    index = 2 * 480000 - 2 - index;

                // ส่วนที่เกินเสียงจริงเป็น zero padding
                frame[n] = index < pcm.Length ? pcm[index] : 0;
                nonzero |= frame[n] != 0;
            }

            Array.Clear(power, 0, power.Length);

            if (nonzero)
            {
                for (int k = 0; k < Bins; k++)
                {
                    double real = 0;
                    double imaginary = 0;

                    for (int n = 0; n < N; n++)
                    {
                        real += frame[n] * cosine[k, n];
                        imaginary += frame[n] * sine[k, n];
                    }

                    power[k] =
                        real * real + imaginary * imaginary;
                }
            }

            for (int m = 0; m < Mels; m++)
            {
                double energy = 0;

                for (int k = 0; k < Bins; k++)
                    energy += filters[m, k] * power[k];

                float log =
                    (float)Math.Log10(Math.Max(energy, 1e-10));

                features[m * Frames + t] = log;
                maxLog = Math.Max(maxLog, log);
            }
        }

        for (int i = 0; i < features.Length; i++)
        {
            features[i] =
                (Math.Max(features[i], maxLog - 8) + 4) / 4;
        }

        return features;
    }
}