import { http, toApiError } from "../../shared/api/http";
import type { EmployeeReadDTO, EmployeeCreateDTO } from "./types";

export const EmployeesApi = {
  async list(): Promise<EmployeeReadDTO[]> {
    try {
      const r = await http.get<EmployeeReadDTO[]>("/employees");
      return r.data;
    } catch (e) { throw toApiError(e); }
  },

  async create(payload: EmployeeCreateDTO): Promise<EmployeeReadDTO> {
    try {
      const r = await http.post<EmployeeReadDTO>("/employees", payload);
      return r.data;
    } catch (e) { throw toApiError(e); }
  },

  async update(id: number, payload: EmployeeCreateDTO): Promise<void> {
    try {
      await http.put<void>(`/employees/${id}`, payload);
    } catch (e) { throw toApiError(e); }
  },

  async remove(id: number): Promise<void> {
    try {
      await http.delete<void>(`/employees/${id}`);
    } catch (e) { throw toApiError(e); }
  },
};
