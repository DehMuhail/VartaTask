import { http, toApiError } from "../../shared/api/http";
import type { DepartmentCreateDTO, DepartmentReadDTO } from "./types";

export const DepartmentsApi = {
  async list(): Promise<DepartmentReadDTO[]> {
    try {
      const r = await http.get<DepartmentReadDTO[]>("/departments");
      return r.data;
    } catch (e) { throw toApiError(e); }
  },

  async create(payload: DepartmentCreateDTO): Promise<DepartmentReadDTO> {
    try {
      const r = await http.post<DepartmentReadDTO>("/departments", payload);
      return r.data;
    } catch (e) { throw toApiError(e); }
  },

  async update(id: number, payload: DepartmentCreateDTO): Promise<void> {
    try {
      await http.put<void>(`/departments/${id}`, payload);
    } catch (e) { throw toApiError(e); }
  },

  async remove(id: number): Promise<void> {
    try {
      await http.delete<void>(`/departments/${id}`);
    } catch (e) { throw toApiError(e); }
  },
};
