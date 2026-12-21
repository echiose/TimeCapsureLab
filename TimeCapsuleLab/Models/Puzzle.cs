
namespace TimeCapsuleLab.Models
{
    public class Puzzle
    {
        //Версия формата файла / File format version
        public int Version { get; set; } = 1;

        //2048-битное число n=p*q / 2048-bit number n=p*q
        public string N { get; set; } = string.Empty;

        //Начальное число для вычислений / Initial number for calculations
        public string A { get; set; } = string.Empty;

        //Количество последовательных операций / Number of consecutive operations
        public int T { get; set; }

        //Замаскированный AES-ключ / Masked AES key
        public string WrappedKey { get; set; } = string.Empty;

        //12-байтовый nonce для AES-GCM / 12-byte nonce for AES-GCM
        public string Nonce { get; set; } = string.Empty;

        //Зашифрованное сообщение / Encrypted message
        public string Ciphertext { get; set; } = string.Empty;
        
        //16-байтовый тег проверки подлинности / 16-byte authentication tag
        public string Tag { get; set; } = string.Empty;
    }
}
