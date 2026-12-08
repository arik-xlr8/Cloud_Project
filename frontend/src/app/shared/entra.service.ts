import { Injectable, inject } from '@angular/core';
import type { PublicClientApplication, AccountInfo } from '@azure/msal-browser';
import { RUNTIME_CONFIG } from './runtime-config';

@Injectable({providedIn:'root'})
export class EntraService {
  private config=inject(RUNTIME_CONFIG);
  readonly configured=!!this.config.entra;
  private client?:PublicClientApplication;
  private account?:AccountInfo;
  // Preload before the user's click; popup is the interactive, Safari-compatible flow.
  private ready=this.initialize();
  private async initialize():Promise<void>{
    if(!this.config.entra)return;
    const {PublicClientApplication}=await import('@azure/msal-browser');
    this.client=new PublicClientApplication({auth:{clientId:this.config.entra.clientId,authority:`https://login.microsoftonline.com/${this.config.entra.tenantId}`,redirectUri:location.origin+'/auth-bridge.html'},cache:{cacheLocation:'memoryStorage'},system:{allowPlatformBroker:false}});
    await this.client.initialize();
  }
  private scopes():string[]{return [`api://${this.config.entra!.audience}/access_as_user`];}
  async popup():Promise<string>{
    await this.ready;if(!this.client)throw new Error('Microsoft girişi henüz yapılandırılmadı.');
    const result=await this.client.acquireTokenPopup({scopes:this.scopes(),prompt:'select_account'});
    this.account=result.account;return result.accessToken;
  }
  async token():Promise<string>{
    await this.ready;if(!this.client||!this.account)throw new Error('Microsoft hesabınızla yeniden giriş yapın.');
    const {CacheLookupPolicy}=await import('@azure/msal-browser');
    // Refresh-token grant only: never rely on an iframe or third-party cookies.
    return (await this.client.acquireTokenSilent({account:this.account,scopes:this.scopes(),cacheLookupPolicy:CacheLookupPolicy.AccessTokenAndRefreshToken})).accessToken;
  }
  clear():void{this.account=undefined;void this.client?.clearCache();}
}
