-- Select a non-empty title cel before running. RGB sprites only.
-- Creates an independent overlay; original art and frame timings are unchanged.
local s,cel=app.activeSprite,app.activeCel
if not s or not cel then return app.alert('Select a non-empty Title cel first.') end
if s.colorMode~=ColorMode.RGB then
  return app.alert('Convert with Sprite > Color Mode > RGB Color first.')
end
if cel.layer.isTilemap then return app.alert('Select a regular image layer.') end
local dlg=Dialog('Neon title')
dlg:combobox{id='mode',label='Effect',options={'Sweep right','Sweep left','Sweep down','Sweep up','Pulse'},option='Sweep right'}
dlg:number{id='first',label='First frame',text='1',decimals=0}
dlg:number{id='last',label='Last frame',text=tostring(#s.frames),decimals=0}
dlg:color{id='edge',label='Neon color',color=Color{r=255,g=65,b=185}}
dlg:color{id='core',label='Highlight',color=Color{r=255,g=235,b=252}}
dlg:slider{id='power',label='Strength %',min=1,max=100,value=85}
dlg:slider{id='width',label='Sweep width %',min=5,max=100,value=30}
dlg:slider{id='dark',label='Protect darks',min=0,max=255,value=90}
dlg:label{text='Uses the selected cel throughout the chosen frames.'}
dlg:label{text='An existing selection limits which pixels are affected.'}
dlg:button{id='ok',text='Generate'}
dlg:button{text='Cancel'}
dlg:show()
local d=dlg.data
if not d.ok then return end
local first,last=math.floor(d.first),math.floor(d.last)
if first<1 or last>#s.frames or last<=first then
  return app.alert('Choose at least two existing frames; Last must exceed First.')
end
local src=Image(cel.image)
local ox,oy=cel.position.x,cel.position.y
local pc=app.pixelColor
local pixels={}
local minx,miny,maxx,maxy=src.width,src.height,-1,-1
local selected=not s.selection.isEmpty
for y=0,src.height-1 do
  for x=0,src.width-1 do
    local p=src:getPixel(x,y)
    local a=pc.rgbaA(p)
    local light=.2126*pc.rgbaR(p)+.7152*pc.rgbaG(p)+.0722*pc.rgbaB(p)
    if a>0 and light>=d.dark and (not selected or s.selection:contains(ox+x,oy+y)) then
      pixels[#pixels+1]={x=x,y=y,a=a}
      minx=math.min(minx,x); maxx=math.max(maxx,x)
      miny=math.min(miny,y); maxy=math.max(maxy,y)
    end
  end
end
if #pixels==0 then return app.alert('No eligible pixels. Lower Protect darks or check the selection.') end
local vertical=d.mode=='Sweep down' or d.mode=='Sweep up'
local reverse=d.mode=='Sweep left' or d.mode=='Sweep up'
local low,high=minx,maxx
if vertical then low,high=miny,maxy end
local half=math.max(1,(high-low+1)*d.width/200)
local function round(v) return math.floor(v+.5) end
local function mix(a,b,t) return round(a+(b-a)*t) end
app.transaction('Generate neon title',function()
  local layer=s:newLayer()
  layer.name='Neon - '..d.mode
  layer.parent=cel.layer.parent
  layer.stackIndex=cel.layer.stackIndex+1
  for frame=first,last do
    local t=(frame-first)/(last-first)
    local travel=reverse and (1-t) or t
    local center=low-half+(high-low+2*half)*travel
    local pulse=.15+.85*(.5-.5*math.cos(2*math.pi*t))
    local img=Image(src.width,src.height,ColorMode.RGB)
    img:clear()
    for _,p in ipairs(pixels) do
      local position=vertical and p.y or p.x
      local energy=math.max(0,1-math.abs(position-center)/half)
      if d.mode=='Pulse' then energy=pulse end
      if energy>0 then
        local hot=energy*energy
        img:drawPixel(p.x,p.y,pc.rgba(
          mix(d.edge.red,d.core.red,hot),
          mix(d.edge.green,d.core.green,hot),
          mix(d.edge.blue,d.core.blue,hot),
          round(p.a*d.power/100*energy)))
      end
    end
    s:newCel(layer,frame,img,Point(ox,oy))
  end
  app.activeLayer=layer
end)
app.refresh()
