using System;
using System.IO;
using System.Media;
using System.Threading.Tasks;

namespace ParentControl.Agent.Services
{
    public class VoicePlayerService
    {
        private readonly string _soundsFolder;

        public VoicePlayerService()
        {
            _soundsFolder = Path.Combine(
                AppContext.BaseDirectory,
                "Sounds");
        }

        public async Task<bool> PlayAsync(string soundId)
        {
            try
            {
                string fileName = "";

                if (soundId == "canhbao1")
                {
                    fileName = "Ban da qua gio cho.wav";
                }
                else if (soundId == "canhbao2")
                {
                    fileName = "Hết giờ chơi_mẹ.wav";
                }
                else if (soundId == "canhbao3")
                {
                    fileName = "Hết giờ chơi_mẹ.wav";
                }
                else
                {
                    Console.WriteLine(
                        "[VOICE] SoundId không hợp lệ: " +
                        soundId);

                    return false;
                }

                string filePath = Path.Combine(
                    _soundsFolder,
                    fileName);

                Console.WriteLine(
                    "[VOICE] SoundId = " + soundId);

                Console.WriteLine(
                    "[VOICE] File = " + filePath);

                if (!File.Exists(filePath))
                {
                    Console.WriteLine(
                        "[VOICE] ❌ KHÔNG TÌM THẤY FILE!");

                    return false;
                }

                Console.WriteLine(
                    "[VOICE] 🔊 BẮT ĐẦU PHÁT ÂM THANH");

                await Task.Run(() =>
                {
                    using (SoundPlayer player =
                        new SoundPlayer(filePath))
                    {
                        player.Load();
                        player.PlaySync();
                    }
                });

                Console.WriteLine(
                    "[VOICE] ✅ ĐÃ PHÁT XONG ÂM THANH");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "[VOICE] ❌ PLAY ERROR");

                Console.WriteLine(
                    ex.ToString());

                return false;
            }
        }
    }
}