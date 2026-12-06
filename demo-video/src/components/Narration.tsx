import { Audio } from "@remotion/media";
import { Sequence, staticFile, useVideoConfig } from "remotion";
import manifest from "../voiceover/manifest.json";

type VoiceLine = { readonly file: string; readonly seconds: number };

const VOICE: Record<string, VoiceLine | undefined> = manifest;

/** Seconds of narration for a line, or 0 if it has not been generated. */
export const voiceSeconds = (id: string) => VOICE[id]?.seconds ?? 0;

/** Plays one generated narration line, starting `at` seconds into its parent. */
export const Narration = ({ id, at }: { readonly id: string; readonly at: number }) => {
  const { fps } = useVideoConfig();
  const line = VOICE[id];
  if (!line) return null;
  return (
    <Sequence name={`Voice · ${id}`} from={Math.round(at * fps)} durationInFrames={Math.ceil(line.seconds * fps) + 1} layout="none">
      <Audio src={staticFile(`voiceover/${line.file}`)} />
    </Sequence>
  );
};
