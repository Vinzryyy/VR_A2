# The Curse of Pharaoh (reboot)

**Main di browser: https://vinzryyy.github.io/VR_A2/** (laptop atau PC, perlu keyboard dan mouse)

Versi modern dari Room 3 di *The Curse of Pharaoh (VR Escape Room)*, proyek tim tahun 2025.
Makam, penjaga, dan ucapannya berasal dari ruangan aslinya. Di V2 alurnya baru: segel matahari pecah menjadi lima keping,
satu di tiap ruang teka-teki (api biru, cahaya dan cermin, timbangan jantung, lantai sungai, sembilan tong).
Kelima keping disusun lagi di meja aula, lalu pintu portal terbuka. Kode, model, tekstur, dan suara dibuat baru; tidak ada aset dari proyek lama.

Game VR aslinya, buatan tim, ada di branch `main` dan di [4n70n1u5k3v1n/VR_A2](https://github.com/4n70n1u5k3v1n/VR_A2).
Font: Archivo, lisensi SIL OFL (`Game/Assets/Pharaoh/Art/Fonts/OFL.txt`).

## Main

WASD jalan, Shift lari, mouse atau panah kiri/kanan melihat, E atau klik kiri memakai, H bantuan, Tab catatan, Esc jeda.

Petunjuk: di luar ruang teka-teki, H memanggil cahaya ke teka-teki berikutnya. Di dalamnya, H memberi tiga tingkat: dorongan, lebih jelas, jawaban.
Ucapan dan prasasti yang penting tercatat sendiri. 

Tiga level, dipilih di layar judul (`Core/Difficulty.cs`), teka-tekinya sama:
- **Easy**: cahaya selalu menuntun, petunjuk muncul sendiri (25 detik macet atau dua kali salah), salah tidak menghapus yang sudah benar.
- **Normal**: bantuan ditawarkan setelah 55 detik macet atau tiga kali salah.
- **Hard**: bantuan tidak ditawarkan, dan petunjuk tidak pernah memberi jawaban.

Gamepad juga didukung.

Aplikasi: `Game/Builds/Mac/The Curse of Pharaoh.app`, dan untuk Windows `Game/Builds/Windows/The-Curse-of-Pharaoh-Windows.zip`
(menu **Pharaoh > Build the Windows version**, perlu modul Windows Build Support (Mono); buang folder `_BackUpThisFolder_…` sebelum dibagikan)

Versi browser: `Game/Builds/Web` (fungsi `TombBuilder.BuildWeb`, perlu modul Web Build Support). Harus dibuka lewat server, bukan klik dua kali. Yang tayang adalah isi branch `gh-pages`.
Di browser satu benda hanya menerima delapan lampu, jadi `Game/ShellChunks.cs` memotong dinding per petak dan `TorchLights.cs` memendekkan jangkauan lampu.

## Aula

Aula Matahari dan Jalan Serigala dibuat setinggi 13,8 m: patung firaun 10 m, tiang papirus, matahari bersayap, dan cahaya dari lubang atap.
`Editor/TombBuilder.cs` (`PlaceGrandeur`) menatanya, `Game/GreatHall.cs` menjalankan adegan saat segel utuh, dan musiknya dibuat `Blender/sounds.py`.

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
