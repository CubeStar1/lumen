import { Video } from "@remotion/media";
import { Interactive, interpolate, Sequence, staticFile, useVideoConfig } from "remotion";
import { Ipad } from "../components/Ipad";
import { Narration, voiceSeconds } from "../components/Narration";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { useTime } from "../components/useTime";
import { clamp, easeOut } from "../theme";
import script from "../voiceover/script.json";

/** The recording cut into clips, in source seconds. Loading screens play fast-forwarded, the rest in real time. */
const CLIPS = [
  { from: 0, to: 10.2, rate: 1 },
  { from: 10.2, to: 39.7, rate: 15, label: "Reading the floor plan" },
  { from: 39.7, to: 109.2, rate: 1 },
  { from: 109.2, to: 136.3, rate: 14, label: "Applying the edit" },
  { from: 136.3, to: 163.2, rate: 1 },
  { from: 163.2, to: 178.8, rate: 8, label: "Applying the edit" },
  { from: 178.8, to: 192.4, rate: 1 },
] as const;

const clipFrames = (clip: (typeof CLIPS)[number], fps: number) => Math.round(((clip.to - clip.from) * fps) / clip.rate);

/** Where a moment of the original recording lands in the edited cut, in seconds. */
const editedSeconds = (sourceSeconds: number) =>
  CLIPS.reduce((sum, clip) => sum + Math.max(0, Math.min(sourceSeconds, clip.to) - clip.from) / clip.rate, 0);

const DEMO_LINES = script.demo.map((line) => ({ id: line.id, at: editedSeconds(line.at) }));

DEMO_LINES.forEach((line, i) => {
  const next = DEMO_LINES[i + 1];
  if (next && line.at + voiceSeconds(line.id) > next.at)
    console.warn(`Narration "${line.id}" runs ${(line.at + voiceSeconds(line.id) - next.at).toFixed(1)} s into "${next.id}". Move it in src/voiceover/script.json.`);
});

/** Length of the edited recording at the given frame rate. */
export const recordingFrames = (fps: number) => CLIPS.reduce((sum, clip) => sum + clipFrames(clip, fps), 0);

const FastForwardBadge = ({ label, rate, seconds }: { readonly label: string; readonly rate: number; readonly seconds: number }) => {
  const time = useTime();
  const { durationInFrames, fps } = useVideoConfig();
  const length = (durationInFrames * 30) / fps;
  const elapsed = Math.min(seconds, (time / 30) * rate);
  return (
    <div
      style={{
        position: "absolute",
        top: 28,
        right: 28,
        display: "flex",
        alignItems: "center",
        gap: 14,
        padding: "12px 20px",
        borderRadius: 999,
        backgroundColor: "rgba(16,27,45,0.82)",
        color: "white",
        fontFamily: "Inter",
        fontSize: 22,
        opacity: interpolate(time, [0, 6, length - 6, length], [0, 1, 1, 0], clamp),
      }}
    >
      <span style={{ fontWeight: 600 }}>▶▶ {rate}×</span>
      <span style={{ width: 1, height: 20, backgroundColor: "rgba(255,255,255,0.3)" }} />
      <span>
        {label} · {Math.floor(elapsed)} s
      </span>
    </div>
  );
};

const Recording = ({ src }: { readonly src: string }) => {
  const { fps } = useVideoConfig();
  let start = 0;
  return (
    <>
      {CLIPS.map((clip, i) => {
        const frames = clipFrames(clip, fps);
        const from = start;
        start += frames;
        return (
          <Sequence key={i} name={"label" in clip ? `${clip.label} (${clip.rate}×)` : `Recording ${clip.from}–${clip.to} s`} from={from} durationInFrames={frames} layout="none">
            <Video
              src={staticFile(src)}
              muted
              trimBefore={Math.round(clip.from * fps)}
              durationInFrames={Math.round((clip.to - clip.from) * fps)}
              playbackRate={clip.rate}
              style={{ position: "absolute", inset: 0, width: "100%", height: "100%", objectFit: "cover" }}
            />
            {"label" in clip ? <FastForwardBadge label={clip.label} rate={clip.rate} seconds={clip.to - clip.from} /> : null}
          </Sequence>
        );
      })}
    </>
  );
};

const Placeholder = () => (
  <div style={{ position: "absolute", inset: 0, display: "flex", alignItems: "center", justifyContent: "center", backgroundColor: "#1B2333" }}>
    <div style={{ fontFamily: "Inter", fontSize: 44, fontWeight: 600, color: "white" }}>Screen recording goes here</div>
  </div>
);

type Props = { readonly recording: string };

const DemoInner = ({ recording }: Props) => {
  const time = useTime();
  return (
    <>
      <div style={{ position: "absolute", left: 110, top: 300, width: 380 }}>
        <SectionLabel index="04" label="Application" />
        <Reveal
          text="Lumen on iPad."
          delay={4}
          stagger={3}
          style={{ marginTop: 22, fontFamily: "Instrument Serif", fontSize: 80, color: "#101B2D", lineHeight: 1.0 }}
        />
        <div style={{ marginTop: 26, fontFamily: "Inter", fontSize: 28, lineHeight: 1.45, color: "#5D584F", opacity: interpolate(time, [20, 36], [0, 1], clamp) }}>
          Screen recording on device: parsing a photo, AR placement, walk-through and plain-language edits.
        </div>
      </div>
      <div
        style={{
          position: "absolute",
          left: 560,
          top: 105,
          opacity: interpolate(time, [4, 20], [0, 1], clamp),
          translate: `0 ${interpolate(time, [4, 34], [80, 0], { ...clamp, easing: easeOut })}px`,
          scale: interpolate(time, [4, 34], [0.96, 1], { ...clamp, easing: easeOut }),
        }}
      >
        <Ipad width={1250} screenAspect={1024 / 704}>{recording ? <Recording src={recording} /> : <Placeholder />}</Ipad>
      </div>
      {recording ? DEMO_LINES.map((line) => <Narration key={line.id} id={line.id} at={line.at} />) : null}
    </>
  );
};

export const Demo = Interactive.create({
  Component: DemoInner,
  layout: "absolute-fill",
  schema: { recording: { type: "string", default: "", description: "Recording in public/, e.g. recording/lumen-app-demo.mp4" } },
});
