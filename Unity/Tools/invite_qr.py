"""Regenerate after changing DailyRun.DownloadUrl with uv run Tools/invite_qr.py."""
# /// script
# dependencies = ["qrcode[pil]==8.2"]
# ///
import re
from pathlib import Path
import qrcode

assets = Path(__file__).resolve().parents[1] / 'Assets'
url = re.search(r'const string DownloadUrl = "([^"]+)"', (assets / 'Game/DailyRun.cs').read_text())[1]
qr = qrcode.QRCode(box_size=4, border=4)
qr.add_data(url, optimize=0)
image = qr.make_image()
print(image.size)
image.save(assets / 'Resources/InviteQR.png')
