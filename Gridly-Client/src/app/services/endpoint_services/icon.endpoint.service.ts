import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from "@angular/common/http";
import { Observable } from 'rxjs/internal/Observable';
import { take } from 'rxjs/internal/operators/take';
import { urlConstants } from '../../constants/url.constants';
import { SearchIconsResultDto } from '../../dtos/searchIconsResultDto';

@Injectable({
  providedIn: 'root'
})
export class IconEndpointService{
  private http = inject(HttpClient);

  search(input: string): Observable<SearchIconsResultDto> {
    const params = new HttpParams().set('SearchTerm', input);
    return this.http.get<SearchIconsResultDto>(urlConstants.icon.search, { params }).pipe(take(1));
  }
}
