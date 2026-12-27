# The Curse of Pharaoh (reboot)

Versi modern dari Room 3 di *The Curse of Pharaoh (VR Escape Room)*, proyek tim tahun 2025.
Alur, teka-teki, dan ucapan para tengkorak mengikuti ruangan aslinya. Kode, model, tekstur, dan suara dibuat baru; tidak ada aset dari proyek lama.

Game VR aslinya, buatan tim, ada di branch `main` dan di [4n70n1u5k3v1n/VR_A2](https://github.com/4n70n1u5k3v1n/VR_A2).
Font: Archivo, lisensi SIL OFL (`Game/Assets/Pharaoh/Art/Fonts/OFL.txt`).

## Main

WASD jalan, Shift lari, mouse melihat, E atau klik kiri memakai, H memanggil cahaya pemandu, Esc jeda. Gamepad juga didukung.

Aplikasi: `Game/Builds/Mac/The Curse of Pharaoh.app`

## Susunan

- `Game/` project Unity 6000.7.1f1 (URP)
  - `Level/tomb.txt` denah makam. Ubah hurufnya, rakit ulang, makamnya ikut berubah.
  - `Core/` aturan permainan, C# murni, dites di `Tests/`
  - `Game/` kontrol, penjaga, pintu, HUD
  - `Editor/` perakit scene: menu **Pharaoh > Rebuild the scene**
- `Blender/` pembuat model (`sculpts.py`, `build_models.py`), tekstur (`textures.py`), dan suara (`sounds.py`)

Scene dirakit oleh skrip, jadi perubahan tangan di `Tomb.unity` hilang saat dirakit ulang. Ubah lewat `Editor/TombBuilder.cs`.

## Uji otomatis

Build `BuildMacForTesting` lalu jalankan dengan `-shots <folder>`: permainan dimainkan sendiri dari awal sampai portal dan fotonya disimpan.
