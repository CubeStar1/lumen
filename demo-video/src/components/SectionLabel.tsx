import { interpolate} from "remotion";
import { useTime } from "./useTime";
import { accent, clamp, easeOut } from "../theme";

export const SectionLabel = ({ index, label }: { readonly index: string; readonly label: string }) => {
  const frame = useTime();
  return (
    <div
      style={{
        display: "flex",
        alignItems: "center",
        gap: 18,
        fontFamily: "Inter",
        fontSize: 24,
        fontWeight: 600,
        letterSpacing: "0.16em",
        textTransform: "uppercase",
        color: "#6F6A60",
        opacity: interpolate(frame, [0, 14], [0, 1], clamp),
      }}
    >
      <span style={{ color: accent }}>{index}</span>
      <span style={{ height: 2, backgroundColor: accent, width: interpolate(frame, [2, 22], [0, 48], { ...clamp, easing: easeOut }) }} />
      <span>{label}</span>
    </div>
  );
};
