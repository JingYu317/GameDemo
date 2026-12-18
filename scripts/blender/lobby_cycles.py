import bpy
from math import radians

def bake_truck(sc,T,material):
    sc.cycles.samples=5
    sc.render.bake.margin=5
    sc.render.bake.margin_type='EXTEND'
    sc.render.bake.use_clear=True
    sc.render.bake.use_selected_to_active=False
    bpy.ops.object.select_all(action='DESELECT')
    for part,key in [('Engine','Coachwork'),('Mast','Carriage'),('Origin','Wheels')]:
        ob=bpy.data.objects['Skin_'+part]
        print('ATLAS',key,flush=True)
        bpy.context.view_layer.objects.active=ob
        ob.select_set(True)
        mesh=ob.data
        mesh.uv_layers.new(name='Atlas')
        mesh.uv_layers.active_index=1
        mesh.uv_layers.active.active_render=True
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=radians(66),island_margin=.002,area_weight=.67,scale_to_bounds=True)
        bpy.ops.object.mode_set(mode='OBJECT')
        src=list(mesh.materials); graphs=[]
        for index,old in enumerate(src):
            m=old.copy();mesh.materials[index]=m
            tree=m.node_tree;create=tree.nodes.new;wire=tree.links.new
            def connect(x,y):
                if isinstance(x,(int,float,tuple)):y.default_value=x
                else:wire(x,y)
            def math(op,a,b):
                f=create('ShaderNodeMath');f.operation=op
                connect(a,f.inputs[0]);connect(b,f.inputs[1]);return f.outputs[0]
            def mix(k,a,b):
                f=create('ShaderNodeMixRGB');connect(k,f.inputs[0]);connect(a,f.inputs[1]);connect(b,f.inputs[2]);return f.outputs[0]
            uv=create('ShaderNodeUVMap');uv.uv_map='Surface'
            for node in list(tree.nodes):
                if node.type=='TEX_IMAGE':wire(uv.outputs[0],node.inputs[0])
            bs=tree.nodes.get('Principled BSDF')
            geom=create('ShaderNodeNewGeometry')
            noise=create('ShaderNodeTexNoise');wire(geom.outputs['Position'],noise.inputs[0])
            noise.inputs['Scale'].default_value=97;noise.inputs['Detail'].default_value=4
            ao=create('ShaderNodeAmbientOcclusion');ao.samples=6;ao.inputs['Distance'].default_value=.187
            oc=ao.outputs['AO']
            edge=math('MULTIPLY',math('SUBTRACT',geom.outputs['Pointiness'],.518),8)
            chip=math('MAXIMUM',0,math('ADD',edge,math('MULTIPLY',math('SUBTRACT',noise.outputs[0],.688),4)))
            chip=math('MINIMUM',1,chip)
            dust=math('SUBTRACT',1,oc)
            name=old.name[4:]
            tint={'Armor':(.032,.163,.134,1),'Edge':(.23,.213,.188,1),'Rubber':(.014,.015,.018,1),'Frame':(.046,.052,.062,1),'Silver':(.49,.481,.457,1)}.get(name,bs.inputs['Base Color'].links[0].from_socket)
            rough={'Armor':.38,'Rubber':.867,'Silver':.206,'Edge':.327}.get(name,.425)
            metal={'Rubber':0,'Armor':.49,'Silver':.93}.get(name,.78)
            if name in ['Rubber','Stripe']:chip=0
            elif name!='Armor':chip=math('MULTIPLY',chip,.44)
            col=mix(chip,tint,(.39,.368,.341,1))
            factor=math('ADD',.33,math('MULTIPLY',oc,.67))
            col=mix(factor,(0,0,0,1),col)
            grain=math('MULTIPLY',math('SUBTRACT',noise.outputs[0],.5),.17)
            rg=math('ADD',rough,math('MULTIPLY',chip,.2-rough))
            rg=math('ADD',grain,math('ADD',rg,math('MULTIPLY',dust,math('SUBTRACT',.85,rg))))
            if name=='Rubber':rg=math('MINIMUM',.92,math('MAXIMUM',.82,rg))
            orm=create('ShaderNodeCombineXYZ');wire(oc,orm.inputs[0]);wire(rg,orm.inputs[1])
            wire(math('ADD',metal,math('MULTIPLY',chip,.915-metal)),orm.inputs[2])
            bump=create('ShaderNodeBump');bump.inputs['Strength'].default_value=.34;bump.inputs['Distance'].default_value=.0016
            wire(noise.outputs[0],bump.inputs['Height']);wire(bump.outputs[0],bs.inputs['Normal'])
            target=create('ShaderNodeTexImage');em=create('ShaderNodeEmission')
            out=tree.nodes.get('Material Output')
            graphs.append((tree,target,em,out,bs,[col,orm.outputs[0]]))
        for k,ext in enumerate(['D.jpg','M.png','N.png']):
            im=bpy.data.images.new(key+ext,2048,2048,alpha=False,is_data=k!=0)
            if k:im.colorspace_settings.name='Non-Color'
            for tree,target,em,out,bs,channels in graphs:
                target.image=im;tree.nodes.active=target;target.select=True
                if k<2:tree.links.new(channels[k],em.inputs[0])
                tree.links.new((bs if k==2 else em).outputs[0],out.inputs[0])
            bpy.ops.object.bake(type='NORMAL' if k==2 else 'EMIT',uv_layer='Atlas')
            im.filepath_raw=str(T/'maps'/(key+ext));im.file_format='JPEG' if k==0 else 'PNG';im.save()
            print('BAKED',im.name,flush=True)
        new=material(key)
        for index,old in enumerate(src):mesh.materials[index]=old if old.name in ['Mat_Ice','Mat_Light'] else new
        mesh.uv_layers.remove(mesh.uv_layers[0])
        bpy.ops.object.material_slot_remove_unused()
        ob.select_set(False)
    sc.cycles.samples=24

