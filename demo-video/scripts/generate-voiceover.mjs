// Generates the narration in src/voiceover/script.json with ElevenLabs text-to-speech.
//   npm run voiceover          real audio (needs ELEVENLABS_API_KEY in .env)
//   npm run voiceover:mock     silent placeholders of the estimated length, no API calls
// Lines whose text, voice and model have not changed since the last run are skipped.
import { createHash } from "node:crypto";
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const ROOT = new URL("..", import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, "$1");
const SCRIPT = join(ROOT, "src/voiceover/script.json");
const MANIFEST = join(ROOT, "src/voiceover/manifest.json");
const OUT_DIR = join(ROOT, "public/voiceover");
const MP3_BYTES_PER_SECOND = 128000 / 8;
const WORDS_PER_SECOND = 2.6;

if (existsSync(join(ROOT, ".env"))) process.loadEnvFile(join(ROOT, ".env"));
const mock = process.argv.includes("--mock");
const force = process.argv.includes("--force");
const apiKey = process.env.ELEVENLABS_API_KEY;
const voiceId = process.env.ELEVENLABS_VOICE_ID || "JBFqnCBsd6RMkjVDRZzb";
const modelId = process.env.ELEVENLABS_MODEL_ID || "eleven_multilingual_v2";

if (!mock && !apiKey) {
  console.error("ELEVENLABS_API_KEY is not set. Add it to demo-video/.env, or run `npm run voiceover:mock`.");
  process.exit(1);
}

const script = JSON.parse(readFileSync(SCRIPT, "utf8"));
const lines = [
  ...Object.entries(script.scenes).map(([id, text]) => ({ id, text })),
  ...script.demo.map(({ id, text }) => ({ id, text })),
];
const manifest = existsSync(MANIFEST) ? JSON.parse(readFileSync(MANIFEST, "utf8")) : {};
mkdirSync(OUT_DIR, { recursive: true });

const fingerprint = (text) => createHash("sha256").update(`${mock ? "mock" : `${voiceId}|${modelId}`}|${text}`).digest("hex").slice(0, 16);

/** A silent 16 kHz mono WAV, so the timeline can be laid out before real audio exists. */
const silentWav = (seconds) => {
  const samples = Math.round(seconds * 16000);
  const buffer = Buffer.alloc(44 + samples * 2);
  buffer.write("RIFF", 0);
  buffer.writeUInt32LE(36 + samples * 2, 4);
  buffer.write("WAVEfmt ", 8);
  buffer.writeUInt32LE(16, 16);
  buffer.writeUInt16LE(1, 20);
  buffer.writeUInt16LE(1, 22);
  buffer.writeUInt32LE(16000, 24);
  buffer.writeUInt32LE(32000, 28);
  buffer.writeUInt16LE(2, 32);
  buffer.writeUInt16LE(16, 34);
  buffer.write("data", 36);
  buffer.writeUInt32LE(samples * 2, 40);
  return buffer;
};

const speak = async (text) => {
  const response = await fetch(`https://api.elevenlabs.io/v1/text-to-speech/${voiceId}?output_format=mp3_44100_128`, {
    method: "POST",
    headers: { "xi-api-key": apiKey, "Content-Type": "application/json", Accept: "audio/mpeg" },
    body: JSON.stringify({
      text,
      model_id: modelId,
      voice_settings: { stability: 0.55, similarity_boost: 0.75, style: 0.1, use_speaker_boost: true, speed: 1 },
    }),
  });
  if (!response.ok) throw new Error(`ElevenLabs ${response.status}: ${await response.text()}`);
  return Buffer.from(await response.arrayBuffer());
};

const next = {};
for (const { id, text } of lines) {
  const hash = fingerprint(text);
  const previous = manifest[id];
  if (!force && previous?.hash === hash && existsSync(join(OUT_DIR, previous.file))) {
    next[id] = previous;
    continue;
  }
  if (previous && existsSync(join(OUT_DIR, previous.file))) rmSync(join(OUT_DIR, previous.file));
  if (mock) {
    const seconds = Math.round((text.split(/\s+/).length / WORDS_PER_SECOND + 0.4) * 100) / 100;
    const file = `${id}.wav`;
    writeFileSync(join(OUT_DIR, file), silentWav(seconds));
    next[id] = { file, seconds, hash, mock: true };
  } else {
    const audio = await speak(text);
    const file = `${id}.mp3`;
    writeFileSync(join(OUT_DIR, file), audio);
    next[id] = { file, seconds: Math.round((audio.length / MP3_BYTES_PER_SECOND) * 100) / 100, hash, mock: false };
  }
  console.log(`${mock ? "mock" : "spoke"} ${id.padEnd(14)} ${next[id].seconds.toFixed(1)} s`);
}

writeFileSync(MANIFEST, JSON.stringify(next, null, 2) + "\n");
const total = Object.values(next).reduce((sum, line) => sum + line.seconds, 0);
console.log(`${Object.keys(next).length} lines, ${total.toFixed(0)} s of narration. Manifest: src/voiceover/manifest.json`);
