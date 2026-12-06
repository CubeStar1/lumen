import type { CSSProperties } from "react";
import { interpolate} from "remotion";
import { useTime } from "./useTime";
import { clamp, easeOut } from "../theme";

type Props = {
  readonly text: string;
  readonly delay?: number;
  readonly stagger?: number;
  readonly style?: CSSProperties;
};

export const Reveal = ({ text, delay = 0, stagger = 3, style }: Props) => {
  const frame = useTime();
  return (
    <div style={{ display: "flex", flexWrap: "wrap", columnGap: "0.24em", ...style }}>
      {text.split(" ").map((word, i) => {
        const t = frame - delay - i * stagger;
        return (
          <span key={i} style={{ display: "inline-block", overflow: "hidden", paddingBottom: "0.12em", marginBottom: "-0.12em" }}>
            <span
              style={{
                display: "inline-block",
                translate: `0 ${interpolate(t, [0, 22], [105, 0], { ...clamp, easing: easeOut })}%`,
                opacity: interpolate(t, [0, 10], [0, 1], clamp),
              }}
            >
              {word}
            </span>
          </span>
        );
      })}
    </div>
  );
};
