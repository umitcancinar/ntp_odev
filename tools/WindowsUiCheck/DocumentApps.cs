using System.Runtime.InteropServices;

namespace WindowsUiCheck;

internal static partial class Program
{
    private static async Task ImageClassifier(Form form, string checkout, string output)
    {
        Capture(form, output, "01-ana-pencere.png");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(7));
        Button train = Field<Button>(form, "_trainButton");
        Label status = Field<Label>(form, "_status");
        train.PerformClick();
        while (!File.Exists(Path.Combine(checkout, "models", "labels.txt")))
        {
            if (!Field<bool>(form, "_busy") ||
                (!status.Text.Contains("Model eğitiliyor") && !status.Text.Contains("Eğitim bitti")))
                throw new InvalidOperationException(status.Text);
            await Task.Delay(250, timeout.Token);
        }
        await WaitUntil(() => train.Enabled, "MobileNetV2 modeli eğitildi ve yeniden yüklendi.", 30);

        var label = Field<Label>(form, "_predictionValue");
        var scores = Field<Label>(form, "_scoresValue");
        Call(form, "SelectImage", Path.Combine(checkout, "dataset", "daire", "daire_01.png"));
        Check(label.Text is "daire" or "kare" && scores.Text.Contains("daire") && scores.Text.Contains("kare")
            && status.Text.Contains("Tahmin tamamlandı") && Field<PictureBox>(form, "_picture").Image != null,
            "Doğrulama görüntüsünün etiketi ve iki sınıfın skoru arayüzde: " + label.Text);
        Capture(form, output, "02-tahmin.png");
    }

    private static async Task Notepad(Form form, string output)
    {
        var title = Field<TextBox>(form, "_txtBaslik");
        var body = Field<TextBox>(form, "_txtIcerik");
        var category = Field<ComboBox>(form, "_cmbKategori");
        var list = Field<ListBox>(form, "_lstNotlar");
        var search = Field<TextBox>(form, "_txtArama");
        var state = Field<ToolStripStatusLabel>(form, "_lblDurum");
        var menu = Field<MenuStrip>(form, "_menu");
        var statusBar = Field<StatusStrip>(form, "_statusStrip");
        var split = form.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<SplitContainer>().Single();
        Check(menu.Bottom <= split.Top && statusBar.Top >= split.Bottom && body.Width > list.Width,
            "Menü ve durum çubuğu görünür, düzenleyici not listesinden geniş.");
        title.Text = "Algoritma notları";
        body.Text = "Diziler ve döngüler için kısa alıştırmalar.";
        Call(form, "NotuKaydet", false);

        Field<Button>(form, "_btnYeni").PerformClick();
        title.Text = "NTP ders notları";
        body.Text = "Nesne; durum ve davranışı birlikte taşır.\r\n\r\nJSON serileştirme ile notlar uygulama kapandıktan sonra da korunur.";
        category.SelectedIndex = Math.Min(1, category.Items.Count - 1);
        await WaitUntil(() => state.Text?.Contains("Kaydedildi") == true, "Düzenleme otomatik olarak JSON dosyasına yazıldı.");
        Check(list.Items.Count >= 2, "İki not listede göründü.");
        Capture(form, output, "01-not-listesi-ve-duzenleme.png");

        search.Text = "NTP";
        Check(list.Items.Count == 1, "Arama yalnız eşleşen notu gösterdi.");
        list.SelectedIndex = 0;
        string path = Path.Combine(Path.GetTempPath(), "NTP-ders-notlari.txt");
        Call(form, "SeciliNotuTxtDosyasinaAktar", Field<object>(form, "_seciliNot"), path);
        Check(File.ReadAllText(path).Contains("JSON serileştirme") && state.Text?.Contains("dışa aktarıldı") == true,
            "TXT dosyası Türkçe metinle yazıldı ve durum çubuğu güncellendi.");
        Capture(form, output, "02-arama-ve-disa-aktarma.png");
        File.Delete(path);
    }

    private static async Task Face(Form form, string fixtures, string output)
    {
        var status = Field<Label>(form, "_status");
        Check(Field<Button>(form, "_open").Enabled, "OpenCV ve Haar cascade açıldı: " + status.Text);
        var results = Field<Label>(form, "_results");
        var store = Field<ListBox>(form, "_samples");
        var input = Field<TextBox>(form, "_label");
        var consent = Field<CheckBox>(form, "_consent");
        var ownFace = Field<CheckBox>(form, "_ownFaceOnly");
        var save = Field<Button>(form, "_save");
        var train = Field<Button>(form, "_train");
        using var sheet = new Bitmap(Path.Combine(fixtures, "sentetik-yuz.png"));

        for (int index = 0; index < 4; index++)
        {
            using var portrait = sheet.Clone(new Rectangle(
                index % 2 * (sheet.Width / 2), index / 2 * (sheet.Height / 2),
                sheet.Width / 2, sheet.Height / 2), sheet.PixelFormat);
            string file = Path.Combine(Path.GetTempPath(), $"sentetik-yuz-{index}.png");
            portrait.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            await (Task)Call(form, "OpenImageFileAsync", file)!;
            File.Delete(file);
            if (index == 0)
            {
                Check(!results.Text.Contains("algılanmadı") && !save.Enabled,
                    "Dosyadan yüz algılandı, onay verilmeden kayıt kapalı.");
                Capture(form, output, "01-yuz-algilama.png");
                ownFace.Checked = true;
                input.Text = "Sentetik Örnek";
                consent.Checked = true;
            }
            if (index == 3) break;

            Call(form, "UpdateControls");
            Check(save.Enabled, "Eğitim örneğinde tam bir sentetik yüz var.");
            save.PerformClick();
            int count = index + 1;
            await WaitUntil(() => store.Items.Cast<string>().Any(x => x.Contains($"{count} örnek")) && train.Enabled,
                $"Sentetik örnek {count} yerel kopyaya eklendi.");
            if (index == 2)
            {
                Field<NumericUpDown>(form, "_threshold").Value = 110;
                train.PerformClick();
                await WaitUntil(() => status.Text.Contains("Eğitim tamamlandı") && train.Enabled,
                    "LBPH üç sentetik fotoğrafla tek etiketli eğitim tamamladı.", 20);
            }
        }

        Check(results.Text.Contains("Sentetik Örnek") && results.Text.Contains("LBPH uzaklığı"),
            "Eğitim dışında tutulan dördüncü fotoğrafın etiketi ve uzaklığı: " + results.Text);
        Capture(form, output, "02-yerel-tanima.png");

        Field<Button>(form, "_start").PerformClick();
        await WaitUntil(() => status.Text.Contains("Kamera aktif") || status.Text.Contains("Kamera açılamadı"),
            "Windows kamera durumu bildirildi.", 20);
        if (status.Text.Contains("Kamera açılamadı"))
        {
            IntPtr alert = GetLastActivePopup(form.Handle);
            Check(alert != form.Handle && alert != IntPtr.Zero, "Kamera hatası ileti kutusunda gösterildi.");
            Check(PostMessageW(alert, 0x0010, IntPtr.Zero, IntPtr.Zero), "Kamera hata iletisi kapatılabildi.");
        }
        await WaitUntil(() => Field<Button>(form, "_open").Enabled, "Kamera isteği arayüze döndü.", 20);
        Console.WriteLine("Kamera: " + status.Text);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetLastActivePopup(IntPtr window);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
