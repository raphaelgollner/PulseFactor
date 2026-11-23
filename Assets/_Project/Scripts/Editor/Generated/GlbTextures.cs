using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Lê as imagens PNG embutidas num GLB do SpaceshipMaker e diz o papel de cada uma
    // (detalhe, normal, emissão, decalques) pelos materiais CH_*. Só o necessário do glTF 2.0.
    public static class GlbTextures
    {
        [Serializable] class TexRef { public int index = -1; }
        [Serializable] class Pbr { public TexRef baseColorTexture = new(); }
        [Serializable] class Mat { public string name; public Pbr pbrMetallicRoughness = new(); public TexRef normalTexture = new(); public TexRef emissiveTexture = new(); }
        [Serializable] class Tex { public int source = -1; }
        [Serializable] class Img { public int bufferView = -1; public string mimeType; }
        [Serializable] class View { public int byteOffset; public int byteLength; }
        [Serializable] class Doc { public Mat[] materials; public Tex[] textures; public Img[] images; public View[] bufferViews; }

        public const string Detail = "detail", Normal = "normal", Emission = "emission", DecalAtlas = "decal";

        // Papel → bytes PNG.
        public static Dictionary<string, byte[]> Read(string glbPath)
        {
            var bytes = File.ReadAllBytes(glbPath);
            if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != 0x46546C67) throw new InvalidDataException($"{glbPath}: não é um GLB");
            int jsonLen = BitConverter.ToInt32(bytes, 12);
            var doc = JsonUtility.FromJson<Doc>(Encoding.UTF8.GetString(bytes, 20, jsonLen));
            int binStart = 20 + jsonLen + 8; // cabeçalho do chunk BIN
            var outp = new Dictionary<string, byte[]>();
            if (doc.materials == null || doc.textures == null || doc.images == null) return outp;

            byte[] Image(int texIndex)
            {
                if (texIndex < 0 || texIndex >= doc.textures.Length) return null;
                var img = doc.images[doc.textures[texIndex].source];
                var v = doc.bufferViews[img.bufferView];
                var data = new byte[v.byteLength];
                Buffer.BlockCopy(bytes, binStart + v.byteOffset, data, 0, v.byteLength);
                return data;
            }

            foreach (var m in doc.materials)
            {
                if (m.name == GeneratedBlockConventions.Primary || m.name == GeneratedBlockConventions.Emissive)
                {
                    Put(outp, Detail, Image(m.pbrMetallicRoughness.baseColorTexture.index));
                    Put(outp, Normal, Image(m.normalTexture.index));
                    Put(outp, Emission, Image(m.emissiveTexture.index));
                }
                else if (m.name == GeneratedBlockConventions.Decal)
                {
                    Put(outp, DecalAtlas, Image(m.pbrMetallicRoughness.baseColorTexture.index));
                }
            }
            return outp;
        }

        static void Put(Dictionary<string, byte[]> d, string key, byte[] data)
        {
            if (data != null && !d.ContainsKey(key)) d[key] = data;
        }
    }
}
