"""Yesil fonlu sandik videosunu oyunun filmine cevirir (ustte resim, altta saydamlik).
python3 Design/Araclar/sandik_filmi.py kaynak.mp4 cikti.mp4"""
import subprocess, sys, numpy as np
from scipy.ndimage import binary_dilation, gaussian_filter
src, out = sys.argv[1:3]; W, H, X, N = 880, 720, 215, 84
p = subprocess.run(['ffmpeg', '-v', 'error', '-i', src, '-frames:v', str(N), '-vf', f'crop={W}:{H}:{X}:0', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True).stdout
f = np.frombuffer(p, np.uint8).reshape(-1, H, W, 3).astype(np.float32)
e = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H*2}', '-r', '24', '-i', '-', '-c:v', 'libx264', '-crf', '17', '-preset', 'slow', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out], stdin=subprocess.PIPE)
side = np.clip(np.minimum(np.arange(W), W - 1 - np.arange(W)) / 120, 0, 1)[None]
for i, a in enumerate(f):
    bg = np.median(np.concatenate([a[660:715, 2:60].reshape(-1, 3), a[660:715, -60:-2].reshape(-1, 3)]), 0)
    ex = a[..., 1] - np.maximum(a[..., 0], a[..., 2])
    al = 1 - np.clip(ex / (bg[1] - max(bg[0], bg[2])), 0, 1)
    rgb = np.clip(a - (1 - al[..., None]) * bg, 0, 255)
    al = np.clip((al - .05) / .90, 0, 1); rgb = np.minimum(rgb, al[..., None] * 255)
    # Sandigin disina tasan isik yesile karisti: rengi sicak isikla yeniden yapilir.
    solid = binary_dilation(al > .93, iterations=4)
    glow = gaussian_filter(np.where(solid, 0, al), 2) * side
    rgb = np.where(solid[..., None], rgb, glow[..., None] * np.array([255, 226, 138], np.float32))
    al = np.where(solid, al, glow * .55)      # yari yariya eklenen isik: arkadakini karartmaz
    if i in (0, 24, N - 1):
        ys, xs = np.where(solid); print(i, 'x', xs.min() + 4, xs.max() - 4, 'y', ys.min() + 4, ys.max() - 4)
    e.stdin.write(np.concatenate([rgb, np.repeat((al * 255)[..., None], 3, 2)]).clip(0, 255).astype(np.uint8).tobytes())
e.stdin.close(); e.wait()
