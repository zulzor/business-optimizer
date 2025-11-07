import { ReactNode } from "react";
import { cn } from "@shared/lib/cn";

type StatusBannerTone = "info" | "warning" | "danger";

const toneStyles: Record<StatusBannerTone, string> = {
  info: "border-slate-200 bg-slate-50 text-slate-700",
  warning: "border-amber-200 bg-amber-50 text-amber-700",
  danger: "border-rose-200 bg-rose-50 text-rose-700",
};

type StatusBannerProps = {
  tone?: StatusBannerTone;
  title?: string;
  message?: string;
  children?: ReactNode;
};

export function StatusBanner({ tone = "info", title, message, children }: StatusBannerProps) {
  return (
    <div className={cn("rounded-xl border px-4 py-3 text-sm", toneStyles[tone])}>
      {title ? <p className="font-medium">{title}</p> : null}
      {message ? <p className={title ? "mt-1" : undefined}>{message}</p> : null}
      {children}
    </div>
  );
}
