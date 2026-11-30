import axios from "axios";

type ErrorRecord = Record<string, unknown>;

function isRecord(value: unknown): value is ErrorRecord {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function getString(value: unknown): string | undefined {
  return typeof value === "string" && value.trim()
    ? value.trim()
    : undefined;
}

function getErrorDetails(value: unknown): string[] {
  if (typeof value === "string") {
    return value.trim() ? [value.trim()] : [];
  }

  if (Array.isArray(value)) {
    return value.flatMap(getErrorDetails);
  }

  if (!isRecord(value)) {
    return [];
  }

  return Object.entries(value).flatMap(([field, messages]) =>
    getErrorDetails(messages).map((message) => `${field}: ${message}`),
  );
}

export function getApiErrorMessage(error: unknown, fallback: string): string {
  const responseData = axios.isAxiosError<unknown>(error)
    ? error.response?.data
    : undefined;

  if (typeof responseData === "string" && responseData.trim()) {
    return responseData.trim();
  }

  if (isRecord(responseData)) {
    const detail = getString(responseData.detail);
    if (detail) return detail;

    const message = getString(responseData.message);
    if (message) return message;

    const details = getErrorDetails(responseData.errors);
    if (details.length > 0) return details.join("\n");

    const title = getString(responseData.title);
    if (title) return title;
  }

  if (error instanceof Error && error.message.trim()) {
    const isGenericHttpError = /^Request failed with status code \d+$/i.test(
      error.message,
    );
    if (!isGenericHttpError) return error.message;
  }

  return fallback;
}
