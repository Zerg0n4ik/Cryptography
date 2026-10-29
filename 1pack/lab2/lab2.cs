using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

public interface IKeyExpansion
{
    byte[][] Expand(byte[] key);
}

public interface IRoundEncryption
{
    byte[] RoundEncription(byte[] data, byte[] key);
}

public interface ISymmetricCode
{
    int BlockSize { get; }
    byte[] Key(byte[] key);
    byte[] Encription(byte[] data);
    byte[] Decription(byte[] data);
}

public enum EncryptMode { ECB, CBC, PCBC, CFB, OFB, CTR, RandomDelta}
public enum StuffingMode { Zeros, ANSIX923, PKCS7, ISO10126 }

public class EncryptionAlgoritm
{
    private ISymmetricCode _code;

    private byte[] _key;
    private EncryptMode _encryptionMode;
    private StuffingMode _stuffingMode;
    private byte[] _iv;
    private object[] _extraParams;

    public EncryptionAlgoritm(
        ISymmetricCode code,
        byte[] key,
        EncryptMode encryptionMode,
        StuffingMode stuffingMode,
        byte[] iv = null,
        params object[] extraParams)
    {
        _code = code;
        _key = key;
        _encryptionMode = encryptionMode;
        _stuffingMode = stuffingMode;
        _iv = iv;
        _extraParams = extraParams;
        _code.Key(_key);
    }

    private byte[] Xor(byte[] a, byte[] b, int length)
    {
        byte[] result = new byte[length];
        for (int i = 0; i < length; i++)
            result[i] = (byte)(a[i] ^ b[i]);
        return result;
    }
    private byte[] ApplyStuffing(byte[] data, int blockSize)
    {
        return _stuffingMode switch
        {
            StuffingMode.Zeros => ApplyZeros(data, blockSize),
            StuffingMode.ANSIX923 => ApplyANSIX923(data, blockSize),
            StuffingMode.PKCS7 => ApplyPKCS7(data, blockSize),
            StuffingMode.ISO10126 => ApplyISO10126(data, blockSize),
            _ => throw new NotSupportedException()
        };
    }

    private byte[] RemoveStuffing(byte[] data)
    {
        return _stuffingMode switch
        {
            StuffingMode.Zeros => RemoveZeros(data),
            StuffingMode.ANSIX923 => RemoveANSIX923(data),
            StuffingMode.PKCS7 => RemovePKCS7(data),
            StuffingMode.ISO10126 => RemoveISO10126(data),
            _ => throw new NotSupportedException()
        };
    }

    private byte[] ApplyZeros(byte[] data, int blockSize)
    {
        int len = data.Length;
        if (len % blockSize == 0) {
            return data;
        }

        int new_len = len + (blockSize - (len % blockSize));
        byte[] answer = new byte[new_len];
        Array.Copy(data, 0, answer, 0, len);
        return answer;
    }

    private byte[] RemoveZeros(byte[] data)
    {
        int count = 0;
        for (int i = data.Length - 1; i >= 0; i--)
        {
            if (data[i] == 0)
            {
                count ++;
            } else
            {
                break;
            }
        }
        
        int len = data.Length - count;
        byte[] answer = new byte[len];
        Array.Copy(data, 0, answer, 0, len);
        return answer;
    }

    private byte[] ApplyPKCS7(byte[] data, int blockSize)
    {
        int padSize = blockSize - (data.Length % blockSize);

        int new_len = data.Length + padSize;
        byte[] answer = new byte[new_len];
        Array.Copy(data, 0, answer, 0, data.Length);

        for (int i = data.Length; i < new_len; i++)
            answer[i] = (byte)padSize;

        return answer;
    }

    private byte[] RemovePKCS7(byte[] data)
    {
        int padSize = (int)data[data.Length - 1];
        int new_len = data.Length - padSize;
        byte[] answer = new byte[new_len];
        Array.Copy(data, 0, answer, 0, new_len);

        return answer;
    }

    private byte[] ApplyISO10126(byte[] data, int blockSize)
    {
        int padSize = blockSize - (data.Length % blockSize);
        int new_len = data.Length + padSize;
        byte[] answer = new byte[new_len];
        Array.Copy(data, 0, answer, 0, data.Length);

        RandomNumberGenerator.Fill(answer.AsSpan(data.Length, padSize - 1));
        answer[new_len - 1] = (byte)padSize;

        return answer;
    }

    private byte[] RemoveISO10126(byte[] data)
    {
        int padSize = (int)data[data.Length - 1];
        int new_len = data.Length - padSize;
        byte[] answer = new byte[new_len];

        Array.Copy(data, 0, answer, 0, new_len);
        return answer;
    }

    private byte[] ApplyANSIX923(byte[] data, int blockSize)
    {
        int padSize = blockSize - (data.Length % blockSize);
        int new_len = data.Length + padSize;
        byte[] answer = new byte[new_len];
        Array.Copy(data, 0, answer, 0, data.Length);

        answer[new_len - 1] = (byte)padSize;

        return answer;
    }

    private byte[] RemoveANSIX923(byte[] data)
    {
        int padSize = data[data.Length - 1];
        int new_len = data.Length - padSize;
        byte[] answer = new byte[new_len];

        Array.Copy(data, 0, answer, 0, new_len);
        return answer;
    }

    private async Task<byte[]> EncryptionMode(byte[] data)
    {
        return _encryptionMode switch
        {
            EncryptMode.ECB => EncryptionECB(data),
            EncryptMode.CBC => await EncryptionCBC(data),
            EncryptMode.PCBC => await EncryptionPCBC(data),
            EncryptMode.CFB => await EncryptionCFB(data),
            EncryptMode.OFB => await EncryptionOFB(data),
            EncryptMode.CTR => await EncryptionCTR(data),
            EncryptMode.RandomDelta => await EncryptionRandomDelta(data),
            _ => throw new NotSupportedException()
        };
    }

    private async Task<byte[]> DecryptionMode(byte[] data)
    {
        return _encryptionMode switch
        {
            EncryptMode.ECB => await DecryptionECB(data),
            EncryptMode.CBC => await DecryptionCBC(data),
            EncryptMode.PCBC => await DecryptionPCBC(data),
            EncryptMode.CFB => await DecryptionCFB(data),
            EncryptMode.OFB => await DecryptionOFB(data),
            EncryptMode.CTR => await DecryptionCTR(data),
            EncryptMode.RandomDelta => await DecryptionRandomDelta(data),
            _ => throw new NotSupportedException()
        };
    }

    private byte[] EncryptionECB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        Parallel.For(0, blocks, i =>
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] encripted = _code.Encription(block);
            Array.Copy(encripted, 0, answer, i * blockSize, blockSize);
        });

        return answer;
    }

    private async Task<byte[]> DecryptionECB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] encripted = _code.Decription(block);
            Array.Copy(encripted, 0, answer, i * blockSize, blockSize);
        }

        return answer;
    }

    private async Task<byte[]> EncryptionCBC(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] firstBlock = new byte[blockSize];

        byte[] oldBlock = new byte[blockSize];
        Array.Copy(data, 0, firstBlock, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            if (i == 0)
            {
                firstBlock = _code.Encription(Xor(firstBlock, _iv, blockSize));
                Array.Copy(firstBlock, 0, answer, 0, blockSize);
                oldBlock = firstBlock;
                continue;
            }

            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] encriptedBlock = _code.Encription(Xor(block, oldBlock, blockSize));

            oldBlock = encriptedBlock;
            Array.Copy(encriptedBlock, 0, answer, i * blockSize, blockSize);
        }

        return answer;
    }

    private async Task<byte[]> DecryptionCBC(byte[] data)
    {

        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];
        byte[] prev = (byte[])_iv.Clone();

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] decrypted = _code.Decription(block);
            byte[] xored = Xor(decrypted, prev, blockSize);
            Array.Copy(xored, 0, answer, i * blockSize, blockSize);

            prev = block;
        }

        return answer;
    }

    private async Task<byte[]> EncryptionCFB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] firstBlock = new byte[blockSize];

        byte[] oldBlock = new byte[blockSize];
        Array.Copy(data, 0, firstBlock, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            if (i == 0)
            {
                byte[] temp = _code.Encription(_iv);
                firstBlock = Xor(firstBlock, temp, blockSize);
                Array.Copy(firstBlock, 0, answer, 0, blockSize);
                oldBlock = firstBlock;
                continue;
            }

            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] tempNext = _code.Encription(oldBlock);
            byte[] encriptedBlock = Xor(block, tempNext, blockSize);

            oldBlock = encriptedBlock;
            Array.Copy(encriptedBlock, 0, answer, i * blockSize, blockSize);
        }

        return answer;
    }

    private async Task<byte[]> DecryptionCFB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] oldBlock = new byte[blockSize];
        Array.Copy(_iv, 0, oldBlock, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] temp = _code.Encription(oldBlock);
            byte[] decryptedBlock = Xor(block, temp, blockSize);

            Array.Copy(decryptedBlock, 0, answer, i * blockSize, blockSize);

            oldBlock = block;
        }

        return answer;
    }

    private async Task<byte[]> EncryptionPCBC(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] oldC = new byte[blockSize];
        Array.Copy(_iv, 0, oldC, 0, blockSize);
        byte[] oldP = new byte[blockSize];

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);


            byte[] t = Xor(block, oldP, blockSize);
            byte[] xored = Xor(t, oldC, blockSize);
            byte[] encriptedBlock = _code.Encription(xored);

            Array.Copy(encriptedBlock, 0, answer, i * blockSize, blockSize);

            oldC = encriptedBlock;
            oldP = block;
        }

        return answer;
    }

    private async Task<byte[]> DecryptionPCBC(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] oldC = new byte[blockSize];
        Array.Copy(_iv, 0, oldC, 0, blockSize);
        byte[] oldP = new byte[blockSize];

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);


            byte[] decrypted = _code.Decription(block);
            byte[] t = Xor(decrypted, oldP, blockSize);
            byte[] xored = Xor(t, oldC, blockSize);
            Array.Copy(xored, 0, answer, i * blockSize, blockSize);

            oldC = block;
            oldP = xored;
        }

        return answer;
    }

    private async Task<byte[]> EncryptionOFB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] prev = new byte[blockSize];
        Array.Copy(_iv, 0, prev, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] gamma = _code.Encription(prev);
            byte[] encrypted = Xor(block, gamma, blockSize);
            Array.Copy(encrypted, 0, answer, i * blockSize, blockSize);

            prev = gamma;
        }

        return answer;
    }

    private async Task<byte[]> DecryptionOFB(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] prev = new byte[blockSize];
        Array.Copy(_iv, 0, prev, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] gamma = _code.Encription(prev);
            byte[] decrypted = Xor(block, gamma, blockSize);
            Array.Copy(decrypted, 0, answer, i * blockSize, blockSize);

            prev = gamma;
        }

        return answer;
    }

    private async Task<byte[]> EncryptionCTR(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] counter = new byte[blockSize];
        Array.Copy(_iv, 0, counter, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] temp = _code.Encription(counter);
            byte[] encriptedBlock = Xor(block, temp, blockSize);
            Array.Copy(encriptedBlock, 0, answer, i * blockSize, blockSize);

            int pos = blockSize - 1;
            while (pos >= 0)
            {
                if (counter[pos] == 255)
                {
                    counter[pos] = 0;
                    pos--;
                }
                else
                {
                    counter[pos]++;
                    break;
                }
            }
        }

        return answer;
    }

    private async Task<byte[]> DecryptionCTR(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] counter = new byte[blockSize];
        Array.Copy(_iv, 0, counter, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] temp = _code.Encription(counter);
            byte[] decryptedBlock = Xor(block, temp, blockSize);
            Array.Copy(decryptedBlock, 0, answer, i * blockSize, blockSize);

            int pos = blockSize - 1;
            while (pos >= 0)
            {
                if (counter[pos] == 255)
                {
                    counter[pos] = 0;
                    pos--;
                }
                else
                {
                    counter[pos]++;
                    break;
                }
            }
        }

        return answer;
    }
    private async Task<byte[]> EncryptionRandomDelta(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] delta = new byte[blockSize];
        Array.Copy((byte[])_extraParams[0], 0, delta, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] gamma = _code.Encription(delta);
            byte[] encriptedBlock = Xor(block, gamma, blockSize);
            Array.Copy(encriptedBlock, 0, answer, i * blockSize, blockSize);

            int deltaIndex = delta.Length - 1;
            int ivIndex = _iv.Length - 1;
            int firstIvIndex = Math.Max(0, _iv.Length - 8);
            int carry = 0;

            while (deltaIndex >= 0)
            {
                int ivByte = ivIndex >= firstIvIndex ? _iv[ivIndex--] : 0;
                int sum = delta[deltaIndex] + ivByte + carry;
                delta[deltaIndex] = (byte)sum;
                carry = sum >> 8;
                deltaIndex--;
            }
        }

        return answer;
    }

    private async Task<byte[]> DecryptionRandomDelta(byte[] data)
    {
        int blockSize = _code.BlockSize;
        int blocks = data.Length / blockSize;
        byte[] answer = new byte[data.Length];

        byte[] delta = new byte[blockSize];
        Array.Copy((byte[])_extraParams[0], 0, delta, 0, blockSize);

        for (int i = 0; i < blocks; i++)
        {
            byte[] block = new byte[blockSize];
            Array.Copy(data, i * blockSize, block, 0, blockSize);

            byte[] gamma = _code.Encription(delta);
            byte[] decryptedBlock = Xor(block, gamma, blockSize);
            Array.Copy(decryptedBlock, 0, answer, i * blockSize, blockSize);

            int deltaIndex = delta.Length - 1;
            int ivIndex = _iv.Length - 1;
            int firstIvIndex = Math.Max(0, _iv.Length - 8);
            int carry = 0;

            while (deltaIndex >= 0)
            {
                int ivByte = ivIndex >= firstIvIndex ? _iv[ivIndex--] : 0;
                int sum = delta[deltaIndex] + ivByte + carry;
                delta[deltaIndex] = (byte)sum;
                carry = sum >> 8;
                deltaIndex--;
            }
        }

        return answer;
    }

    public async Task<byte[]> EncryptAsync(byte[] data)
    {
        byte[] padded = ApplyStuffing(data, _code.BlockSize);
        return await EncryptionMode(padded);
    }

    public async Task<byte[]> DecryptAsync(byte[] data)
    {
        byte[] padded = await DecryptionMode(data);
        return RemoveStuffing(padded);
    }

    public async Task EncryptAsync(string inputPath, string outputPath)
    {
        byte[] data = await File.ReadAllBytesAsync(inputPath);
        byte[] result = await EncryptAsync(data);
        await File.WriteAllBytesAsync(outputPath, result);
    }

    public async Task DecryptAsync(string inputPath, string outputPath)
    {
        byte[] data = await File.ReadAllBytesAsync(inputPath);
        byte[] result = await DecryptAsync(data);
        await File.WriteAllBytesAsync(outputPath, result);
    }
}
