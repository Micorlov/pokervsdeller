/** Export the titled store icon and the matching Unity launcher artwork. */
const fs = require('node:fs/promises');
const path = require('node:path');
let sharp;
try { sharp = require('sharp'); } catch {
  // Codex desktop supplies an optional image-processing runtime. Other
  // environments can install Sharp or expose it through NODE_PATH.
  sharp = require(path.join(require('node:os').homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp'));
}
const root = path.resolve(__dirname, '..');
const green = '#00382F';

async function main() {
  const assets = path.join(root, 'design');
  const out = path.join(root, 'store/out');
  await fs.mkdir(out, { recursive: true });
  const icon = await sharp(path.join(assets, 'icon-woman-cards-source.png'))
    .resize(1024, 1024).removeAlpha().png().toBuffer();
  const launcher = path.join(root, 'Unity/Assets/DealerIcon.png');
  await fs.writeFile(launcher, icon);
  const background = await sharp({ create: { width: 1024, height: 1024, channels: 3, background: green } }).png().toBuffer();
  // Android masks the middle 72dp of its 108dp adaptive canvas. Padding keeps
  // the same composition inside that viewport instead of magnifying her face.
  // Sharp applies extension after resizing. Keep the complete layer at 1024px.
  const foreground = await sharp(launcher).resize(684, 684)
    .extend({ top: 170, bottom: 170, left: 170, right: 170, extendWith: 'copy' })
    .png().toBuffer();
  await sharp(launcher).resize(48, 48).png().toFile(path.join(out, 'favicon.png'));
  await sharp(icon).resize(512, 512).ensureAlpha().png().toFile(path.join(out, 'store-icon-512.png'));
  await fs.writeFile(path.join(out, 'icon-1024.png'), icon);
  await fs.writeFile(path.join(out, 'adaptive-foreground-1024.png'), foreground);
  await fs.writeFile(path.join(out, 'adaptive-background-1024.png'), background);
  console.log('Updated store icons from the reviewed master.');
}
main().catch(error => { console.error(error); process.exitCode = 1; });
