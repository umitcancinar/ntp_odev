using System.Net;
using System.Net.Sockets;
#if SPEECH
using System.Speech.Recognition;
using System.Speech.Synthesis;
#endif

namespace WindowsUiCheck;

internal static partial class Program
{
    private static async Task Chat(Form form, string output)
    {
        int port;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }
        var serverClients = Field<ListView>(form, "clients");
        var log = Field<RichTextBox>(form, "serverLog");
        Field<NumericUpDown>(form, "serverPort").Value = port;
        Field<Button>(form, "start").PerformClick();
        await WaitUntil(() => Field<Label>(form, "serverStatus").Text.Contains("Sunucu açık"), "Sunucu loopback üzerinde açıldı.");

        using var peer = (Form)Activator.CreateInstance(form.GetType())!;
        peer.Show();
        foreach (var (client, username) in new[] { (form, "Çağrı"), (peer, "İpek") })
        {
            client.Controls.OfType<TabControl>().Single().SelectedIndex = 1;
            Field<NumericUpDown>(client, "clientPort").Value = port;
            Field<TextBox>(client, "username").Text = username;
            Field<Button>(client, "connect").PerformClick();
            await WaitUntil(() => Field<Button>(client, "send").Enabled, username + " bağlandı.");
        }
        await WaitUntil(() => serverClients.Items.Count == 2, "Sunucu iki istemciyi görüyor.");

        const string greeting = "Merhaba İpek, Türkçe karakterler: ığüş 😊";
        const string reply = "Merhaba Çağrı. Mesaj ulaştı.";
        Field<TextBox>(form, "message").Text = greeting;
        Field<Button>(form, "send").PerformClick();
        var peerConversation = Field<RichTextBox>(peer, "conversation");
        await WaitUntil(() => peerConversation.Text.Contains(greeting), "Çağrı'nın Türkçe ve emojili mesajı ulaştı.");
        Field<TextBox>(peer, "message").Text = reply;
        Field<Button>(peer, "send").PerformClick();
        await WaitUntil(() => Field<RichTextBox>(form, "conversation").Text.Contains(reply) && log.Text.Contains(reply),
            "İpek'in yanıtı diğer istemcide ve sunucu günlüğünde.");
        Capture(peer, output, "02-iki-istemci-mesajlasma.png");

        form.Controls.OfType<TabControl>().Single().SelectedIndex = 0;
        Capture(form, output, "01-sunucu-iki-istemci.png");
        Field<Button>(form, "stop").PerformClick();
        await WaitUntil(() => !Field<Button>(peer, "send").Enabled, "Sunucu durunca istemci gönderimi kapandı.");
        peer.Close();
        await WaitUntil(() => peer.IsDisposed, "İkinci sohbet penceresi temiz kapandı.");
    }

    private static async Task KeyEvents(Form form, string output)
    {
        var start = Field<Button>(form, "start");
        var stop = Field<Button>(form, "stop");
        var state = Field<Label>(form, "state");
        var practice = Field<TextBox>(form, "practice");
        var log = Field<RichTextBox>(form, "output");
        form.Activate();
        practice.Focus();
        await WaitUntil(() => form.ContainsFocus && Form.ActiveForm == form, "Deneme formu klavye odağında.");
        Raise(form, "OnKeyPress", new KeyPressEventArgs('Ş'));
        Check(log.TextLength == 0 && state.Text.Contains("DURDURULDU"), "Kayıt dururken yerel tuş olayı eklenmedi.");
        start.PerformClick();
        Raise(form, "OnKeyDown", new KeyEventArgs(Keys.A));
        Raise(form, "OnKeyPress", new KeyPressEventArgs('ş'));
        Raise(form, "OnKeyUp", new KeyEventArgs(Keys.A));
        Check(log.Text.Contains("KeyDown") && log.Text.Contains("KeyPress") && log.Text.Contains("KeyUp")
            && log.Text.Contains("ş"), "Yalnızca formun yerel KeyDown, KeyPress ve KeyUp olayları işlendi.");
        Capture(form, output, "03-form-ici-tus-olaylari.png");

        using var other = new Form { Text = "Odak kontrolü", Size = new Size(220, 100) };
        other.Show();
        other.Activate();
        await WaitUntil(() => Form.ActiveForm == other && !stop.Enabled, "Başka pencereye geçince kayıt kendiliğinden durdu.");
        string previous = log.Text;
        Raise(form, "OnKeyPress", new KeyPressEventArgs('Z'));
        Check(log.Text == previous, "Odak dışındayken deneme girdisi kaydedilmedi.");
        other.Close();
        Capture(form, output, "04-odak-kaybi.png");
    }

    private static async Task Game(Form form, string output)
    {
        var status = Field<Label>(form, "status");
        var pause = Field<Button>(form, "pause");
        var score = Field<Label>(form, "score");
        Raise(form, "OnKeyDown", new KeyEventArgs(Keys.Space));
        Raise(form, "OnKeyUp", new KeyEventArgs(Keys.Space));
        Check(status.Text.Contains("Oynanıyor"), "Boşluk ile oyun başladı.");
        Raise(form, "OnKeyDown", new KeyEventArgs(Keys.P));
        Raise(form, "OnKeyUp", new KeyEventArgs(Keys.P));
        Check(status.Text.Contains("Duraklatıldı") && pause.Text.Contains("Devam et"),
            "P tuşu oyunu duraklattı.");
        Capture(form, output, "03-duraklatildi.png");
        pause.PerformClick();
        await WaitUntil(() => status.Text.Contains("Oyun bitti"), "Devam edince çarpışma ve oyun sonu göründü.");
        Capture(form, output, "04-oyun-bitti.png");
        Raise(form, "OnKeyDown", new KeyEventArgs(Keys.R));
        Raise(form, "OnKeyUp", new KeyEventArgs(Keys.R));
        Check(status.Text.Contains("Oynanıyor") && score.Text == "Skor: 0", "R tuşu oyunu ve skoru sıfırladı.");
    }

#if SPEECH
    private static async Task Speech(Form form, string output)
    {
        var input = Field<RichTextBox>(form, "_input");
        var speak = Field<Button>(form, "_speak");
        var pause = Field<Button>(form, "_pause");
        var resume = Field<Button>(form, "_resume");
        var stop = Field<Button>(form, "_stop");
        var status = Field<Label>(form, "_status");
        var voices = Field<ComboBox>(form, "_voices");
        var listen = Field<Button>(form, "_listen");
        Check(!speak.Enabled && status.Text.Contains("Mikrofon kapalı"), "Boş metin ve kapalı mikrofon başlangıç durumu.");
        if (voices.Items.Count == 0)
            throw new InvalidOperationException("Windows çalıştırıcısında SAPI sentez sesi yok.");

        input.Text = string.Join(" ", Enumerable.Repeat("This is a Windows speech test with a longer passage.", 15));
        speak.PerformClick();
        if (pause.Enabled)
        {
            Check(!listen.Enabled, "Okuma sürerken mikrofon başlatılamıyor.");
            pause.PerformClick();
            Check(resume.Enabled && status.Text.Contains("duraklatıldı"), "Okuma duraklatıldı.");
            Capture(form, output, "03-okuma-durumu.png");
            resume.PerformClick();
            Check(pause.Enabled, "Okuma kaldığı yerden sürdü.");
            stop.PerformClick();
            await WaitUntil(() => speak.Enabled, "Sesli okuma iptali tamamlandı.");
        }
        else
        {
            Check(status.Text.Contains("başlatılamadı"), "Ses aygıtı için görünür geri bildirim: " + status.Text);
            Capture(form, output, "03-okuma-durumu.png");
        }

        using var synth = new SpeechSynthesizer();
        using var wave = new MemoryStream();
        const string sample = "Windows speech test.";
        var english = synth.GetInstalledVoices().FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.Name == "en-US");
        if (english is not null) synth.SelectVoice(english.VoiceInfo.Name);
        synth.SetOutputToWaveStream(wave);
        synth.Speak(sample);
        synth.SetOutputToNull();
        Check(wave.Length > 100, $"Gerçek SAPI motoru WAV üretti: {wave.Length} bayt.");

        var recognizer = SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(r => r.Culture.Name == "en-US");
        if (recognizer is null)
        {
            Console.WriteLine("DONANIM/SAPI SINIRI: en-US dikte tanıyıcısı kurulu değil.");
            return;
        }
        using var reader = new SpeechRecognitionEngine(recognizer);
        reader.LoadGrammar(new DictationGrammar());
        wave.Position = 0;
        reader.SetInputToWaveStream(wave);
        RecognitionResult? result = reader.Recognize(TimeSpan.FromSeconds(9));
        Check(!string.IsNullOrWhiteSpace(result?.Text), "SAPI üretilen WAV sesini metne çevirdi.");
        Console.WriteLine("WAV (mikrofonsuz): " + result!.Text);
    }
#endif
}
