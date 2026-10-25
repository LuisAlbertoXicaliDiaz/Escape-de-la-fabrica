using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Música de fondo generada por código (el proyecto no incluye archivos de audio).
/// Cada pista es un bucle sin cortes construido con capas sintetizadas:
///   - Menú: pads lentos en La menor (La-Fa-Do-Sol), bajo suave, zumbido grave y viento.
///   - Exploración: la misma armonía con pulso de bombo, arpegio metálico y golpes industriales.
///   - Alarma: Re menor tenso, bombo en cada tiempo, bajo pulsante y destellos de sirena.
/// Se genera una vez por pista y se reutiliza.
/// </summary>
public static class MusicaProcedural
{
    public enum Pista { Menu, Exploracion, Alarma }

    const int Frecuencia = 22050;
    static readonly Dictionary<Pista, AudioClip> cache = new Dictionary<Pista, AudioClip>();

    public static AudioClip Obtener(Pista pista)
    {
        if (cache.TryGetValue(pista, out var clip) && clip != null) return clip;
        clip = Generar(pista);
        cache[pista] = clip;
        return clip;
    }

    static float Midi(int nota) => 440f * Mathf.Pow(2f, (nota - 69) / 12f);

    static AudioClip Generar(Pista pista)
    {
        bool alarma = pista == Pista.Alarma, menu = pista == Pista.Menu;
        float bpm = alarma ? 124f : menu ? 70f : 84f;
        int tiemposPorAcorde = alarma ? 4 : 8;
        int[][] acordes = alarma
            ? new[] { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 } }   // Rem Sib Do La
            : new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } }; // Lam Fa Do Sol
        int ciclos = alarma ? 2 : menu ? 1 : 2;

        float tiempo = 60f / bpm;
        float duracionAcorde = tiempo * tiemposPorAcorde;
        float duracion = duracionAcorde * acordes.Length * ciclos;
        int n = Mathf.CeilToInt(duracion * Frecuencia);
        var datos = new float[n];
        var azar = new System.Random(pista.GetHashCode() + 7);

        float pad = 0f, viento = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Frecuencia;
            int indiceAcorde = (int)(t / duracionAcorde) % acordes.Length;
            int ciclo = (int)(t / (duracionAcorde * acordes.Length));
            float tAcorde = t % duracionAcorde;
            int[] acorde = acordes[indiceAcorde];
            float tiempoActual = t / tiempo;
            float tTiempo = t % tiempo;
            float tCorchea = t % (tiempo * 0.5f);
            int corchea = (int)(t / (tiempo * 0.5f));
            float s = 0f;

            // Pad: tres notas con dos osciladores ligeramente desafinados, suavizado con un filtro paso bajo.
            float env = Mathf.Clamp01(tAcorde / 0.35f) * Mathf.Clamp01((duracionAcorde - tAcorde) / 0.35f);
            float bruto = 0f;
            foreach (int nota in acorde)
            {
                float f = Midi(nota);
                bruto += Mathf.Sin(2f * Mathf.PI * f * 0.997f * t) + Mathf.Sin(2f * Mathf.PI * f * 1.003f * t)
                       + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
            }
            pad += 0.06f * (bruto - pad);
            s += pad * env * (alarma ? 0.07f : 0.1f);

            // Bajo: fundamental una octava abajo, en cada tiempo (alarma: en cada corchea).
            float fBajo = Midi(acorde[0] - 12);
            float tNotaBajo = alarma ? tCorchea : tTiempo;
            s += Mathf.Sin(2f * Mathf.PI * fBajo * t) * Mathf.Exp(-tNotaBajo * (alarma ? 9f : 3f)) * (menu ? 0.12f : 0.18f);

            // Zumbido grave y viento (ruido filtrado).
            viento += 0.02f * ((float)azar.NextDouble() * 2f - 1f - viento);
            s += viento * (alarma ? 0.15f : 0.35f) + Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.03f;

            if (!menu)
            {
                // Bombo: síntesis con caída de tono. Exploración: tiempos 1 y 3; alarma: todos.
                int numTiempo = (int)tiempoActual % 4;
                if (alarma || numTiempo == 0 || numTiempo == 2)
                {
                    float fk = 48f + 110f * Mathf.Exp(-tTiempo * 30f);
                    s += Mathf.Sin(2f * Mathf.PI * fk * tTiempo) * Mathf.Exp(-tTiempo * 9f) * (alarma ? 0.45f : 0.28f);
                }
                // Charles metálico en corcheas.
                float ruido = (float)azar.NextDouble() * 2f - 1f;
                s += ruido * Mathf.Exp(-tCorchea * 55f) * (corchea % 2 == 1 ? 0.06f : 0.03f);
                // Golpe industrial (parciales inarmónicos) en el último tiempo de cada dos compases.
                if (numTiempo == 3 && ((int)(tiempoActual / 4) % 2 == 1))
                {
                    float e = Mathf.Exp(-tTiempo * 10f);
                    s += (Mathf.Sin(2f * Mathf.PI * 523f * tTiempo) + 0.7f * Mathf.Sin(2f * Mathf.PI * 1311f * tTiempo)
                          + 0.4f * Mathf.Sin(2f * Mathf.PI * 2437f * tTiempo)) * e * 0.05f;
                }
            }

            // Arpegio pulsado (exploración: segundo ciclo; menú: suave todo el rato).
            if (menu || (!alarma && ciclo == 1))
            {
                int nota = acorde[corchea % 3] + 12;
                float f = Midi(nota);
                float pluck = Mathf.Exp(-tCorchea * (menu ? 3.5f : 6f));
                s += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 3f * t)) * pluck * (menu ? 0.045f : 0.06f);
            }

            // Sirena: barrido cada dos compases en la pista de alarma.
            if (alarma)
            {
                float fase = (t % (tiempo * 8f)) / (tiempo * 8f);
                float fs = 600f + 280f * Mathf.Sin(fase * Mathf.PI * 2f);
                s += Mathf.Sin(2f * Mathf.PI * fs * t) * 0.035f * Mathf.Sin(fase * Mathf.PI);
            }

            datos[i] = s;
        }

        // Normaliza y suaviza los extremos para que el bucle no haga clic.
        float max = 0.0001f;
        foreach (float v in datos) max = Mathf.Max(max, Mathf.Abs(v));
        int borde = Frecuencia / 50;
        for (int i = 0; i < n; i++)
        {
            float k = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / (float)borde);
            datos[i] = datos[i] / max * 0.8f * k;
        }

        var clip = AudioClip.Create("Musica_" + pista, n, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
