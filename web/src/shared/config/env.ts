const REQUIRED_ENV_VARS = ["NEXT_PUBLIC_API_URL"] as const;

type EnvVar = (typeof REQUIRED_ENV_VARS)[number];
type OptionalEnvVar = "NEXT_PUBLIC_DEV_EMAIL" | "NEXT_PUBLIC_DEV_PASSWORD";

const envCache: Partial<Record<EnvVar, string>> = {};
const FALLBACKS: Partial<Record<EnvVar, string>> = {
  NEXT_PUBLIC_API_URL: "http://127.0.0.1:8000",
};
const OPTIONAL_FALLBACKS: Partial<Record<OptionalEnvVar, string>> = {
  NEXT_PUBLIC_DEV_EMAIL: "admin@bizopt.local",
  NEXT_PUBLIC_DEV_PASSWORD: "admin123",
};

if (typeof window === "undefined" && process.env.NODE_ENV === "development") {
  REQUIRED_ENV_VARS.forEach((name) => {
    if (!process.env[name]) {
      console.warn(`[env] Variable "${name}" is not defined in .env.local`);
    }
  });
}

export function getEnv(name: EnvVar): string {
  if (envCache[name]) {
    return envCache[name]!;
  }

  const value = process.env[name];
  if (!value) {
    if (process.env.NODE_ENV === "production") {
      throw new Error(`Required environment variable "${name}" is missing.`);
    }
    if (FALLBACKS[name]) {
      console.warn(`Environment variable "${name}" is not defined. Using fallback "${FALLBACKS[name]}".`);
      envCache[name] = FALLBACKS[name]!;
      return envCache[name]!;
    }
    console.warn(`Environment variable "${name}" is not defined. Using fallback "".`);
    envCache[name] = "";
    return envCache[name]!;
  }

  envCache[name] = value;
  return value;
}

export function getOptionalEnv(name: OptionalEnvVar): string | null {
  const value = process.env[name];
  if (value) {
    return value;
  }

  if (process.env.NODE_ENV !== "production" && OPTIONAL_FALLBACKS[name]) {
    console.warn(`Environment variable "${name}" is not defined. Using fallback "${OPTIONAL_FALLBACKS[name]}".`);
    return OPTIONAL_FALLBACKS[name]!;
  }

  return null;
}

export const API_BASE_URL = () => getEnv("NEXT_PUBLIC_API_URL");
export const DEV_EMAIL = () => getOptionalEnv("NEXT_PUBLIC_DEV_EMAIL");
export const DEV_PASSWORD = () => getOptionalEnv("NEXT_PUBLIC_DEV_PASSWORD");
