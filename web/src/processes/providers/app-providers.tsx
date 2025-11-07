"use client";

import { ReactNode } from "react";
import { ReactQueryProvider } from "./react-query-provider";
import { Toaster } from "sonner";
import { DevAuthGate } from "./dev-auth-gate";

type Props = {
  children: ReactNode;
};

export function AppProviders({ children }: Props) {
  return (
    <ReactQueryProvider>
      <DevAuthGate />
      {children}
      <Toaster richColors position="top-right" />
    </ReactQueryProvider>
  );
}
