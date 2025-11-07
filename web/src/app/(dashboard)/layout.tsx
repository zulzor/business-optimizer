import { ReactNode } from "react";
import { DashboardLayout } from "@widgets/layout";

type Props = {
  children: ReactNode;
};

export default function DashboardRootLayout({ children }: Props) {
  return <DashboardLayout>{children}</DashboardLayout>;
}
