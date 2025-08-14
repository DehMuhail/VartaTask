import axios, { AxiosError } from "axios";

const baseURL = import.meta.env.VITE_API_BASE_URL || "https://localhost:7137/api"; //to make it work without .env file 

export const http = axios.create({
  baseURL,
  headers: { "Content-Type": "application/json" },
});

export type ApiError = { status?: number; message: string };

export function toApiError(e: unknown): ApiError {
  if (axios.isAxiosError(e)) {
    const err = e as AxiosError<any>;
    return {
      status: err.response?.status,
      message:
        (err.response?.data && (err.response.data.message || err.response.data.error)) ||
        err.message ||
        "API error",
    };
  }
  return { message: "Unknown error" };
}
