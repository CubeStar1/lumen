import type { CSSProperties } from "react";
import { Img, staticFile } from "remotion";
import { useTime } from "./useTime";

const FILES_PER_SECOND = 60;

type Props = {
  readonly folder: string;
  readonly files: number;
  readonly delay?: number;
  readonly style?: CSSProperties;
};

/** Plays a Unity-rendered image sequence (60 files per second), holding the first and last frames. */
export const Sequence3D = ({ folder, files, delay = 0, style }: Props) => {
  const time = useTime();
  const index = Math.min(files - 1, Math.max(0, Math.floor(((time - delay) * FILES_PER_SECOND) / 30)));
  return <Img src={staticFile(`seq/${folder}/${String(index).padStart(3, "0")}.webp`)} style={{ position: "absolute", ...style }} />;
};
